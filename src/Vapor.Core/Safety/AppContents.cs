using Vapor.Core.Catalog;

namespace Vapor.Core.Safety;

/// <summary>What the files of an app must have, and must not have.</summary>
public static class AppContents
{
    /// <summary>The programs that the catalog names, as files on this platform.</summary>
    public static IEnumerable<string> Programs(AppRelease app, string platform) =>
        app.Commands.Values.Concat(app.Shortcuts.Values).Select(path => File(path, platform)).Distinct(StringComparer.Ordinal);

    /// <summary>On Windows .exe is always added, also when the name has a dot.</summary>
    public static string File(SafePath program, string platform) =>
        platform.StartsWith("win-", StringComparison.Ordinal) ? program + ".exe" : program.ToString();

    public static Problem? Check(AppRelease app, string platform, IReadOnlySet<string> files)
    {
        var missing = Programs(app, platform).FirstOrDefault(program => !files.Contains(program));
        if (missing is not null) return Problem.MissingProgram with { Detail = missing };
        foreach (var file in files)
        {
            var kept = app.Keep.FirstOrDefault(keep => SafePath.InArchive(file) is { } path && keep.Contains(path), default);
            if (kept != default) return Problem.KeptFolderInside with { Detail = kept.ToString() };
        }
        return null;
    }
}
