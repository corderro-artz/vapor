using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Catalog;

public sealed record Catalog(string Name, string Title, string? Homepage, IReadOnlyList<Product> Products,
    IReadOnlyList<Notice> Notices);

public sealed record Notice(string Path, Problem Problem, string? Program = null);

public enum Kind { App, Library, Theme, Web }

public sealed record WebApp(string Manifest, string Id);

public sealed record Product(ProductId Id, Kind Kind, string Name, string Summary, string Publisher, string License,
    string? Repo, string? Homepage, string? Url, WebApp? Pwa, IReadOnlyDictionary<SemVersion, string> Pulled,
    IReadOnlyList<Release> Versions)
{
    public SemVersion? Newest(string platform, string? program = null) =>
        VersionChoice.Choose(Versions.Where(release => Available(release, platform, program)).Select(r => r.Version), Pulled);

    private static bool Available(Release release, string platform, string? program) => release switch
    {
        AppRelease app => app.For(platform) is not null,
        LibraryRelease => true,
        ThemeRelease theme => program is null ? theme.Downloads.Count != 0 : theme.Downloads.ContainsKey(program),
    };
}

public closed record Release(SemVersion Version);

public sealed record AppRelease(SemVersion Version, IReadOnlyDictionary<string, Download> Downloads,
    IReadOnlyDictionary<string, SafePath> Commands, IReadOnlyDictionary<string, SafePath> Shortcuts,
    IReadOnlyList<SafePath> Keep) : Release(Version)
{
    public Download? For(string platform) => Build(platform) is { } build ? Downloads[build] : null;

    /// <summary>The platform whose download this computer gets. Only Windows on Arm can take another one's.</summary>
    public string? Build(string platform) => Downloads.ContainsKey(platform) ? platform
        : platform == "win-arm64" && Downloads.ContainsKey("win-x64") ? "win-x64" : null;
}

public sealed record LibraryRelease(SemVersion Version, IReadOnlyList<Package> Packages) : Release(Version);

public sealed record ThemeRelease(SemVersion Version, IReadOnlyDictionary<string, Download> Downloads) : Release(Version);

public sealed record Package(string Registry, string Name, string? Label);

public sealed record Download(string Url, Sha256 Hash, long Size, SafePath? Folder);
