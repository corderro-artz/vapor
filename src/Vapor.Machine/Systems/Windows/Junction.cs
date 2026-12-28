using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Vapor.Machine.Systems.Windows;

/// <summary>A folder that leads to another one. .NET has a method for symbolic links and none for this.</summary>
[SupportedOSPlatform("windows")]
internal static partial class Junction
{
    private const uint Write = 0x40000000;
    private const uint OpenExisting = 3;
    private const uint OpenFolderItself = 0x02000000 | 0x00200000;
    private const uint SetReparsePoint = 0x000900A4;
    private const uint MountPoint = 0xA0000003;

    internal static void Make(string link, string target)
    {
        Directory.CreateDirectory(link);
        try
        {
            using var folder = CreateFile(link, Write, 0, 0, OpenExisting, OpenFolderItself, 0);
            if (folder.IsInvalid) throw Failed(link);
            var data = Describe(Path.GetFullPath(target));
            if (!DeviceIoControl(folder, SetReparsePoint, data, data.Length, 0, 0, out _, 0)) throw Failed(link);
        }
        catch (IOException)
        {
            Directory.Delete(link);
            throw;
        }
    }

    private static IOException Failed(string link) => new($"{link} can't be linked: {new Win32Exception().Message}");

    /// <summary>The layout is Windows' own REPARSE_DATA_BUFFER: a head, then the path for Windows and the one for people.</summary>
    private static byte[] Describe(string target)
    {
        const int Head = 8;
        const int Paths = 16;
        var real = Encoding.Unicode.GetBytes(@"\??\" + target);
        var shown = Encoding.Unicode.GetBytes(target);
        var data = new byte[Paths + real.Length + 2 + shown.Length + 2];
        BinaryPrimitives.WriteUInt32LittleEndian(data, MountPoint);
        Short(4, data.Length - Head);
        Short(8, 0);
        Short(10, real.Length);
        Short(12, real.Length + 2);
        Short(14, shown.Length);
        real.CopyTo(data, Paths);
        shown.CopyTo(data, Paths + real.Length + 2);
        return data;

        void Short(int at, int value) => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(at), checked((ushort)value));
    }

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint how, uint flags, nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputSize, nint output,
        int outputSize, out int returned, nint overlapped);
}
