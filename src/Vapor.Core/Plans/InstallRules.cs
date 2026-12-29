using Vapor.Core.Catalog;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Plans;

/// <summary>Turns what is known into a plan, or into the reason why there is none.</summary>
public static class InstallRules
{
    /// <summary>The catalog doesn't say what a product unpacks to. nfty and crispr take 2.5 times their download.</summary>
    private const int SpaceForEachByte = 4;

    public static Answer<Choice> Choose(InstallRequest request, InstalledProduct? installed)
    {
        var product = request.Product;
        if (product.Kind == Kind.Library) return Problem.IsLibrary with { Detail = $"vapor add {product.Id}" };
        if (product.Kind != Kind.App) return Problem.KindNotYet;
        if (installed is not null) return Compare(request, installed);
        return Fresh(request);
    }

    private static Answer<Choice> Fresh(InstallRequest request)
    {
        var product = request.Product;

        if (request.Exact is { } exact)
        {
            if (product.Pulled.TryGetValue(exact, out var reason)) return Problem.Pulled with { Detail = reason };
            if (!product.Versions.Any(release => release.Version == exact)) return Problem.NoVersion;
        }
        var version = VersionChoice.Choose(Available(request), product.Pulled, null, request.Prereleases, request.Exact);
        var chosen = product.Versions.OfType<AppRelease>().FirstOrDefault(release => release.Version == version);
        return chosen?.Build(request.Platform) is { } build ? new NewApp(chosen, chosen.Downloads[build], build) : Problem.NoDownload;
    }

    private static IEnumerable<SemVersion> Available(InstallRequest request) => request.Product.Versions.OfType<AppRelease>()
        .Where(release => release.For(request.Platform) is not null).Select(release => release.Version);

    private static Answer<Choice> Compare(InstallRequest request, InstalledProduct installed)
    {
        var current = installed.Current;
        if (request.Exact is { } exact && exact != current.Version) return Take(request, installed, exact);
        if (HashChanged(request.Product, current)) return Problem.HashChanged;
        if (request.Goal != Goal.Install) return Upgrade(request, installed);
        return new AlreadyInstalled(installed, Newer(request.Product, installed, request.Platform, request.Prereleases),
            request.Product.Pulled.GetValueOrDefault(current.Version));
    }

    private static Answer<Choice> Upgrade(InstallRequest request, InstalledProduct installed)
    {
        var current = installed.Current.Version;
        var pulled = request.Product.Pulled.GetValueOrDefault(current);
        // From a pulled version the best good one is taken, also when that is an older one.
        var best = VersionChoice.Choose(Available(request), request.Product.Pulled, current, request.Prereleases);
        if (best is not { } version || version == current) return new AlreadyInstalled(installed, null, pulled);
        if (pulled is null && request.Goal == Goal.UpgradeAll && IsSkipped(installed, version))
            return new AlreadyInstalled(installed, null, null) { Skipped = version };
        return Take(request, installed, version);
    }

    /// <summary>A rollback left it, or something older than what it left.</summary>
    public static bool IsSkipped(InstalledProduct installed, SemVersion version) => installed.Skip is { } skip && !(version > skip);

    /// <summary>Another version than the one in use.</summary>
    private static Answer<Choice> Take(InstallRequest request, InstalledProduct installed, SemVersion version)
    {
        if (installed.Previous?.Version is { } previous && previous.Version == version && !request.Product.Pulled.ContainsKey(version))
            return HashChanged(request.Product, previous) ? Problem.HashChanged : new OnDisk();
        return Fresh(request with { Exact = version });
    }

    public static bool HashChanged(Product product, InstalledVersion current) => current.Hash != Sha256.Unknown &&
        product.Versions.OfType<AppRelease>().FirstOrDefault(release => release.Version == current.Version) is { } release
        && release.Downloads.TryGetValue(current.Platform, out var download) && download.Hash != current.Hash;

    /// <summary>The version an upgrade would bring. Going back from a pulled one is never called newer.</summary>
    public static SemVersion? Newer(Product product, InstalledProduct installed, string platform, bool prereleases = false)
    {
        var available = Available(new(installed.Source, product, null, prereleases, platform));
        var best = VersionChoice.Choose(available, product.Pulled, installed.Current.Version, prereleases);
        return best > installed.Current.Version ? best : null;
    }

    /// <param name="request">What was asked for.</param>
    /// <param name="app">The version that was chosen.</param>
    /// <param name="facts">What is on the computer.</param>
    /// <param name="installed">The version that is in use, which stays on the disk as the one before.</param>
    public static Answer<InstallPlan> Plan(InstallRequest request, NewApp app, InstallFacts facts, InstalledProduct? installed = null)
    {
        var product = request.Product;
        if (PlanFacts.Refuse(product.Id, facts) is { } problem) return problem;
        if (facts.FreeBytes < app.Download.Size * SpaceForEachByte)
            return Problem.NoSpace with { Detail = $"needed  {Megabytes(app.Download.Size * SpaceForEachByte)}\nfree    {Megabytes(facts.FreeBytes.Value)}" };

        var release = app.Release;
        var (shortcuts, skipped) = PlanFacts.Shortcuts(release.Shortcuts, facts);
        var record = new InstalledProduct(request.Source, product.Id, Kind.App, new(release.Version, app.Download.Hash, app.Build),
            installed?.AsPrevious(), null, release.Commands, shortcuts, release.Keep);
        return new InstallPlan(record, release, app.Download, app.Build != request.Platform, PlanFacts.Clashes(facts, installed), skipped);
    }

    private static string Megabytes(long bytes) => FormattableString.Invariant($"{bytes / 1_000_000} MB");
}
