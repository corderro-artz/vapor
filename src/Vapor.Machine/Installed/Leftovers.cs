namespace Vapor.Machine.Installed;

/// <summary>Folders that are on their way in or out. Their names say so, and the next run may always delete them.</summary>
internal static class Leftovers
{
    private const string New = ".new-";
    private const string Old = ".old-";

    internal static string Fresh(string parent) => Path.Combine(parent, New + Path.GetRandomFileName());

    internal static bool Is(string path) => Path.GetFileName(path) is { } name
        && (name.StartsWith(New, StringComparison.Ordinal) || name.StartsWith(Old, StringComparison.Ordinal));

    /// <summary>Moves a folder out of the way. That fails as a whole while a program in it is open, and a deletion would not.</summary>
    internal static string PutAside(string folder)
    {
        var aside = Path.Combine(Path.GetDirectoryName(folder)!, Old + Path.GetRandomFileName());
        Move(folder, aside);
        return aside;
    }

    /// <summary>A virus scanner can hold a new file for a moment, and Windows then refuses the move.</summary>
    internal static void Move(string from, string to)
    {
        for (var count = 0; ; count++)
        {
            try
            {
                Directory.Move(from, to);
                return;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException && count < 20 && OperatingSystem.IsWindows())
            {
                Thread.Sleep(100);
            }
        }
    }

    /// <summary>
    /// Windows can't delete a program that is running, but it can move it. So vapor's own files go to the temporary
    /// folder, where they can be deleted at any time.
    /// </summary>
    internal static void DeleteRunning(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            File.Move(file, Path.Combine(Path.GetTempPath(), "vapor-removed-" + Path.GetRandomFileName()));
        }
    }

    /// <summary>What can't be deleted now is left for the next run. A link to a kept folder goes, and never what it leads to.</summary>
    internal static void Delete(string folder)
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }
}
