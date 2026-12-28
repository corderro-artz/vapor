using System.Text.RegularExpressions;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Catalog;

internal static partial class Releases
{
    private static SemVersion? Version(VersionFile file, string number) =>
        number == file.Version ? SemVersion.Parse(number) : null;

    internal static bool IsPlatform(string name) =>
        name is "win-x64" or "win-arm64" or "linux-x64" or "linux-arm64" or "osx-x64" or "osx-arm64";

    internal static Answer<Release> App(AppFile file, string number)
    {
        if (Version(file, number) is not { } version) return Problem.InvalidVersion;
        if (file.Downloads.Count == 0) return Problem.InvalidDownload;
        var downloads = new Dictionary<string, Download>(StringComparer.Ordinal);
        foreach (var (target, item) in file.Downloads)
        {
            if (!IsPlatform(target)) return Problem.InvalidDownload;
            if (ReadDownload(item, number, target) is not { } download) return Problem.InvalidDownload;
            downloads.Add(target, download);
        }
        return Programs.Read(file, version, downloads);
    }

    internal static Answer<Release> Theme(ThemeFile file, string number, string path, List<Notice> notices)
    {
        if (Version(file, number) is not { } version) return Problem.InvalidVersion;
        if (file.Downloads.Count == 0) return Problem.InvalidDownload;
        var downloads = new Dictionary<string, Download>(StringComparer.Ordinal);
        foreach (var (target, item) in file.Downloads)
        {
            if (target is not ("vscode" or "zed"))
            {
                notices.Add(new(path, Problem.UnknownProgram, target));
                continue;
            }
            if (ReadDownload(item, number, target) is not { } download) return Problem.InvalidDownload;
            downloads.Add(target, download);
        }
        return new ThemeRelease(version, downloads);
    }

    [GeneratedRegex(@"^https://github\.com/[^/]+/[^/]+/releases/download/([^/]+)/")]
    private static partial Regex GitHubRelease { get; }

    private static Download? ReadDownload(ThemeDownload item, string version, string target)
    {
        if (!Checks.Link(item.Url) || Sha256.Parse(item.Sha256) is not { } hash) return null;
        if (item.Size is < 1 or > 2147483648 || !ValidFile(item, target)) return null;
        if (!MatchesRelease(item.Url, version)) return null;
        var folder = (item as AppDownload)?.Folder;
        var safe = SafePath.Parse(folder);
        if (folder is not null && safe is null) return null;
        return new(item.Url, hash, item.Size, safe);
    }

    private static bool MatchesRelease(string url, string version)
    {
        var tag = GitHubRelease.Match(url);
        if (!tag.Success) return true;
        var name = Uri.UnescapeDataString(tag.Groups[1].Value);
        return name == version || name == "v" + version;
    }

    private static bool ValidFile(ThemeDownload item, string target)
    {
        if (item.Url.IndexOfAny(['?', '#']) >= 0) return false;
        return target switch
        {
            "vscode" => item.Url.EndsWith(".vsix", StringComparison.Ordinal),
            "zed" => item.Size <= 10485760 && item.Url.EndsWith(".json", StringComparison.Ordinal),
            _ => item.Url.EndsWith(".zip", StringComparison.Ordinal) || item.Url.EndsWith(".tar.gz", StringComparison.Ordinal),
        };
    }

    [GeneratedRegex(@"^(@[a-z0-9][a-z0-9._-]*/)?[a-z0-9][a-z0-9._-]*\z")]
    private static partial Regex Npm { get; }

    [GeneratedRegex(@"^[A-Za-z0-9_]+([.-][A-Za-z0-9_]+)*\z")]
    private static partial Regex Nuget { get; }

    internal static Answer<Release> Library(LibraryFile file, string number)
    {
        if (Version(file, number) is not { } version) return Problem.InvalidVersion;
        if (file.Packages.Length == 0) return Problem.InvalidPackage;
        var labels = new HashSet<string>(StringComparer.Ordinal);
        var packages = new List<Package>();
        foreach (var item in file.Packages)
        {
            if (!ValidName(item)) return Problem.InvalidPackage;
            if (item.Label is null && file.Packages.Length > 1) return Problem.InvalidPackage;
            if (item.Label is { } label && (ProductId.Parse(label) is null || !labels.Add(label)))
                return Problem.InvalidPackage;
            packages.Add(new(item.Registry, item.Name, item.Label));
        }
        return new LibraryRelease(version, packages);
    }

    private static bool ValidName(PackageFile item) => item.Name.Length <= 214 && item.Registry switch
    {
        "nuget" => Nuget.IsMatch(item.Name),
        "npm" => Npm.IsMatch(item.Name),
        _ => false,
    };
}
