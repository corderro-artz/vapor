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
        if (request.Exact is { } exact && exact != current.Version)
            return Problem.VersionChangeNotYet with { Detail = $"{current.Version} stays." };
        if (HashChanged(request.Product, current)) return Problem.HashChanged;
        return new AlreadyInstalled(installed, Newer(request.Product, installed, request.Platform, request.Prereleases),
            request.Product.Pulled.GetValueOrDefault(current.Version));
    }

    public static bool HashChanged(Product product, InstalledVersion current) =>
        product.Versions.OfType<AppRelease>().FirstOrDefault(release => release.Version == current.Version) is { } release
        && release.Downloads.TryGetValue(current.Platform, out var download) && download.Hash != current.Hash;

    /// <summary>The version an upgrade would bring. Going back from a pulled one is never called newer.</summary>
    public static SemVersion? Newer(Product product, InstalledProduct installed, string platform, bool prereleases = false)
    {
        var available = Available(new(installed.Source, product, null, prereleases, platform));
        var best = VersionChoice.Choose(available, product.Pulled, installed.Current.Version, prereleases);
        return best > installed.Current.Version ? best : null;
    }

    public static Answer<InstallPlan> Plan(InstallRequest request, NewApp app, InstallFacts facts)
    {
        var product = request.Product;
        if (product.Id.ToString() != "vapor" && facts.Commands.Any(command => command.Name is "vapor" or "vaporsoft"))
            return Problem.ReservedCommand;
        if (facts.Commands.FirstOrDefault(command => command.InTheWay) is { } blocked)
            return Problem.CommandInTheWay with { Detail = blocked.Name };
        if (!facts.CanMakeCommands && facts.Commands.Count != 0) return Problem.NoLauncher;
        if (facts.FreeBytes < app.Download.Size * SpaceForEachByte)
            return Problem.NoSpace with { Detail = $"needed  {Megabytes(app.Download.Size * SpaceForEachByte)}\nfree    {Megabytes(facts.FreeBytes.Value)}" };

        var release = app.Release;
        var wanted = facts.CanMakeShortcuts ? release.Shortcuts : new Dictionary<string, SafePath>();
        var shortcuts = wanted.Where(item => !facts.TakenShortcuts.Contains(item.Key))
            .ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal);
        var record = new InstalledProduct(request.Source, product.Id, Kind.App, new(release.Version, app.Download.Hash, app.Build),
            null, null, release.Commands, shortcuts, release.Keep);
        return new InstallPlan(record, release, app.Download, app.Build != request.Platform,
            [.. facts.Commands.Where(command => command.Product is not null || command.Other is not null)
                .Select(command => new Clash(command.Name, command.Product, command.Other))],
            [.. wanted.Keys.Where(name => !shortcuts.ContainsKey(name))]);
    }

    private static string Megabytes(long bytes) => FormattableString.Invariant($"{bytes / 1_000_000} MB");
}
