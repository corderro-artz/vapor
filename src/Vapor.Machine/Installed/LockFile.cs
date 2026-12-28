using Vapor.Core;

namespace Vapor.Machine.Installed;

/// <summary>Held while vapor changes something. The system frees it when a program ends, also after a crash.</summary>
internal static class LockFile
{
    private static readonly TimeSpan s_pause = TimeSpan.FromMilliseconds(250);
    private const int Tries = 240;

    /// <param name="path">The lock file.</param>
    /// <param name="clock">Waits a minute in all.</param>
    /// <param name="waiting">Called once, when another vapor has it.</param>
    /// <param name="stop">Stops waiting.</param>
    internal static async Task<IDisposable> TakeAsync(string path, TimeProvider clock, Action waiting, CancellationToken stop)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        for (var count = 0; ; count++)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException error)
            {
                if (count == Tries) throw new ProblemException(Problem.Busy, error);
            }
            if (count == 0) waiting();
            await Task.Delay(s_pause, clock, stop).ConfigureAwait(false);
        }
    }
}
