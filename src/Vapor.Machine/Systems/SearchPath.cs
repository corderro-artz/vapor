using Vapor.Core.Plans;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Systems;

/// <summary>The folders in which a terminal looks for a command.</summary>
/// <param name="value">What PATH says.</param>
/// <param name="commands">The folder with vapor's own commands.</param>
/// <param name="endings">The endings a program can have.</param>
internal sealed class SearchPath(string value, string commands, IReadOnlyList<string> endings)
{
    // Windows allows quotes and names of variables. A relative folder depends on where the person is.
    private readonly string[] _folders = [.. value.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
        .Select(folder => Environment.ExpandEnvironmentVariables(folder.Trim('"'))).Where(Path.IsPathFullyQualified)
        .Select(folder => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)))];

    internal bool HasCommands => Array.Exists(_folders, IsCommands);

    /// <summary>The first program with this name that isn't in vapor's own folder.</summary>
    internal OtherProgram? Find(string name)
    {
        var afterOurs = false;
        foreach (var folder in _folders)
        {
            if (IsCommands(folder))
            {
                afterOurs = true;
                continue;
            }
            var file = endings.Select(ending => Path.Combine(folder, name + ending)).FirstOrDefault(CanRun);
            if (file is not null) return new(file, !afterOurs);
        }
        return null;
    }

    private bool IsCommands(string folder) => Folders.AreSame(folder, Path.TrimEndingDirectorySeparator(commands));

    private static bool CanRun(string file)
    {
        if (!File.Exists(file)) return false;
        const UnixFileMode Run = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        return OperatingSystem.IsWindows() || (File.GetUnixFileMode(file) & Run) != 0;
    }
}
