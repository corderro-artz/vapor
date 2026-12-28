using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Vapor.StandIn;

/// <summary>Ctrl+C, pressed by a program.</summary>
internal static partial class ConsoleKeys
{
    /// <summary>Undoes "ignore Ctrl+C", which a program inherits from the one that started it.</summary>
    public static void Listen() => Check(SetConsoleCtrlHandler(0, false));

    /// <summary>Sends it to every program in this console.</summary>
    public static void Press() => Check(GenerateConsoleCtrlEvent(0, 0));

    private static void Check(bool worked)
    {
        if (!worked) throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleCtrlHandler(nint handler, [MarshalAs(UnmanagedType.Bool)] bool add);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GenerateConsoleCtrlEvent(uint key, uint group);
}
