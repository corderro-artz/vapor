using System.Text.RegularExpressions;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Catalog;

internal static partial class Programs
{
    [GeneratedRegex(@"\.(exe|com|cmd|bat|ps1|vbs|js|sh)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Script { get; }

    internal static Answer<Release> Read(AppFile file, SemVersion version, Dictionary<string, Download> downloads)
    {
        if (file.Commands is null && file.Shortcuts is null) return Problem.InvalidApp;
        if (ReadMap(file.Commands, false) is not { } commands || ReadMap(file.Shortcuts, true) is not { } shortcuts)
            return Problem.InvalidApp;
        var keep = KeptFolders(file.Keep, commands.Values.Concat(shortcuts.Values));
        return keep is null ? Problem.InvalidApp : new AppRelease(version, downloads, commands, shortcuts, keep);
    }

    internal static List<SafePath>? KeptFolders(string[]? folders, IEnumerable<SafePath> programs)
    {
        if (folders is { Length: 0 }) return null;
        var keep = new List<SafePath>();
        foreach (var folder in folders ?? [])
        {
            if (SafePath.Parse(folder) is not { } safe) return null;
            if (keep.Any(other => other.Contains(safe) || safe.Contains(other))) return null;
            if (programs.Any(safe.Contains)) return null;
            keep.Add(safe);
        }
        return keep;
    }

    internal static Dictionary<string, SafePath>? ReadMap(Dictionary<string, string>? values, bool shortcuts)
    {
        var paths = new Dictionary<string, SafePath>(StringComparer.Ordinal);
        if (values is { Count: 0 }) return null;
        foreach (var (name, program) in values ?? [])
        {
            if (!ValidName(name, shortcuts)) return null;
            if (SafePath.Parse(program) is not { } path || Script.IsMatch(program)) return null;
            paths.Add(name, path);
        }
        return paths;
    }

    private static bool ValidName(string name, bool shortcut) => shortcut
        ? !name.StartsWith('.') && !name.Contains('/', StringComparison.Ordinal)
            && SafeText.Valid(name, 60) && SafePath.Parse(name) is not null
        : ProductId.Parse(name) is not null;
}
