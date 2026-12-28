using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace Vapor.Machine.Systems.Windows;

/// <summary>Reads and writes .lnk files, which only Windows' own COM class can do.</summary>
[SupportedOSPlatform("windows")]
internal static partial class ShellLink
{
    private const uint InProcess = 1;
    private const uint PathAsWritten = 4;
    private const int LongestPath = 1024;
    private static readonly Guid s_class = new("00021401-0000-0000-C000-000000000046");
    private static readonly PropertyKey s_appId = new(new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5);

    internal static void Write(string path, Shortcut shortcut) => Run(link =>
    {
        link.SetPath(shortcut.Program);
        link.SetWorkingDirectory(Path.GetDirectoryName(shortcut.Program)!);
        var text = Marshal.StringToCoTaskMemUni(shortcut.Id);
        try
        {
            var store = (IPropertyStore)link;
            store.SetValue(s_appId, PropertyText.Of(text));
            store.Commit();
        }
        finally
        {
            Marshal.FreeCoTaskMem(text);
        }
        ((IPersistFile)link).Save(path, false);
        return true;
    });

    /// <summary>The program it starts, or null for a shortcut to something else, or a file that isn't one.</summary>
    internal static string? Read(string path)
    {
        try
        {
            return Run(link =>
            {
                ((IPersistFile)link).Load(path, 0);
                var text = new char[LongestPath];
                link.GetPath(text, text.Length, 0, PathAsWritten);
                var program = new string(text, 0, Math.Max(0, Array.IndexOf(text, '\0')));
                return program.Length == 0 ? null : program;
            });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The class wants a thread that nothing else shares.</summary>
    private static T Run<T>(Func<IShellLink, T> work)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                Marshal.ThrowExceptionForHR(CoCreateInstance(s_class, 0, InProcess, typeof(IShellLink).GUID, out var link));
                result = work(link);
            }
            catch (Exception error) when (error is COMException or ArgumentException or InvalidCastException)
            {
                failure = ExceptionDispatchInfo.Capture(new IOException($"Windows refused the shortcut: {error.Message}", error));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                failure = ExceptionDispatchInfo.Capture(error);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
        return result;
    }

    [LibraryImport("ole32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int CoCreateInstance(in Guid type, nint outer, uint context, in Guid wanted, out IShellLink link);
}

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct PropertyKey(Guid Group, uint Number);

/// <summary>Windows' PROPVARIANT, holding a text.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly struct PropertyText
{
    private readonly ushort _kind;
    private readonly ushort _unused1;
    private readonly ushort _unused2;
    private readonly ushort _unused3;
    private readonly nint _text;
    private readonly nint _unused4;

    private PropertyText(nint text) => (_kind, _unused1, _unused2, _unused3, _text, _unused4) = (31, 0, 0, 0, text, 0);

    internal static PropertyText Of(nint text) => new(text);
}

// The order of the methods is Windows' own. Those that vapor doesn't call only hold their place.
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("000214F9-0000-0000-C000-000000000046")]
internal partial interface IShellLink
{
    public void GetPath([Out, MarshalUsing(CountElementName = nameof(size))] char[] path, int size, nint found, uint flags);
    public void GetIDList();
    public void SetIDList();
    public void GetDescription();
    public void SetDescription();
    public void GetWorkingDirectory();
    public void SetWorkingDirectory(string folder);
    public void GetArguments();
    public void SetArguments();
    public void GetHotkey();
    public void SetHotkey();
    public void GetShowCmd();
    public void SetShowCmd();
    public void GetIconLocation();
    public void SetIconLocation();
    public void SetRelativePath();
    public void Resolve();
    public void SetPath(string path);
}

[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("0000010B-0000-0000-C000-000000000046")]
internal partial interface IPersistFile
{
    public void GetClassID();
    public void IsDirty();
    public void Load(string path, uint mode);
    public void Save(string path, [MarshalAs(UnmanagedType.Bool)] bool remember);
}

[GeneratedComInterface]
[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
internal partial interface IPropertyStore
{
    public void GetCount();
    public void GetAt();
    public void GetValue();
    public void SetValue(in PropertyKey key, in PropertyText value);
    public void Commit();
}
