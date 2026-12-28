using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Vapor.Machine.Systems.Windows;

/// <summary>The person's own PATH in the registry. Entries such as %USERPROFILE% stay as they are written.</summary>
/// <param name="folder">The folder with the commands.</param>
[SupportedOSPlatform("windows")]
internal sealed partial class RegistryPath(string folder) : IUserPath
{
    private const string Key = "Environment";
    private const string Value = "Path";

    public bool Has() => PathList.Has(Read(), folder);

    public PathChange Add()
    {
        var value = Read();
        if (PathList.Has(value, folder)) return new(false);
        Write(PathList.Add(value, folder));
        return new(true);
    }

    public void Remove()
    {
        var value = Read();
        if (PathList.Has(value, folder)) Write(PathList.Remove(value, folder));
    }

    private static string Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(Key);
        return key?.GetValue(Value, "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string ?? "";
    }

    private static void Write(string value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        var kind = key.GetValue(Value) is null ? RegistryValueKind.ExpandString : key.GetValueKind(Value);
        key.SetValue(Value, value, kind);
        // Windows Explorer then reads it again, so that terminals it starts from now on have it.
        _ = Send(0xFFFF, 0x001A, 0, Key, 0x0002, 1000, out _);
    }

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint Send(nint window, uint message, nint first, string second, uint flags, uint milliseconds, out nint result);
}
