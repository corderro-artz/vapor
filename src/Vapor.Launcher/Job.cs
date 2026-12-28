using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Vapor.Launcher;

/// <summary>
/// Ends the program when the launcher ends, and leaves alone what the program has opened.
/// .NET's own KillOnParentExit would close those windows too.
/// </summary>
internal static partial class Job
{
    private const uint KillOnClose = 0x2000;
    private const uint ChildrenStayOut = 0x1000;
    private const int ExtendedLimits = 9;

    /// <summary>
    /// The handle is never closed here: Windows does that, however the launcher ends, and that ends the program.
    /// If Windows refuses, the program is already running and simply isn't held.
    /// </summary>
    internal static unsafe void Hold(Process process)
    {
        var job = CreateJobObjectW(0, 0);
        var limits = new Limits { Flags = KillOnClose | ChildrenStayOut };
        if (job != 0 && SetInformationJobObject(job, ExtendedLimits, &limits, (uint)sizeof(Limits)))
            AssignProcessToJobObject(job, process.Handle);
    }

    // JOBOBJECT_EXTENDED_LIMIT_INFORMATION. Only the flags are used.
    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct Limits
    {
        private readonly long _processTime, _jobTime;
        public uint Flags;
        private readonly nuint _smallest, _largest;
        private readonly uint _active;
        private readonly nuint _affinity;
        private readonly uint _priority, _scheduling;
        private fixed ulong _counters[6];
        private readonly nuint _processMemory, _jobMemory, _peakProcess, _peakJob;
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint CreateJobObjectW(nint security, nint name);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool SetInformationJobObject(nint job, int kind, Limits* limits, uint size);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(nint job, nint process);
}
