using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine;
using Vapor.Machine.Installed;

namespace Vapor.Cli.Commands;

/// <summary>Finds what an upgrade would do. It changes nothing.</summary>
internal sealed class UpgradePlanning(Computer computer, Catalog catalog, bool prereleases)
{
    private readonly Planning _planning = new(computer, prereleases);

    /// <param name="names">What the person typed. With nothing, everything that is installed.</param>
    internal IEnumerable<Outcome> Plan(IReadOnlyList<string> names)
    {
        var entries = computer.Records.All();
        if (names.Count == 0) return entries.Select(entry => Plan(entry, Goal.UpgradeAll)).ToArray();
        var known = entries.Select(entry => entry.FullName).ToArray();
        return names.Distinct(StringComparer.Ordinal).Select(name => Names.Match(name, known) is { } here
            ? Plan(entries.Single(entry => entry.FullName == here), Goal.Upgrade)
            : Absent.Of(catalog, name)).ToArray();
    }

    private Outcome Plan(Entry entry, Goal goal)
    {
        if (entry.Product is not { } installed) return new(entry.FullName) { Problem = Absent.Explain(entry.Problem!, entry.Id) };
        var outcome = new Outcome(entry.FullName) { Before = installed, Verb = "upgraded" };
        // Each product is only upgraded from the catalog it came from.
        if (installed.Source != catalog.Name) return outcome with { Note = "its catalog is gone" };
        if (catalog.Products.FirstOrDefault(product => product.Id == installed.Id) is not { } product)
            return outcome with { Note = "no longer in the catalog" };
        var request = new InstallRequest(catalog.Name, product, null, prereleases, Session.Platform) { Goal = goal };
        var planned = _planning.Plan(request, outcome);
        return product.Pulled.TryGetValue(installed.Current.Version, out var reason) ? Pulled(planned, installed, reason) : planned;
    }

    /// <summary>Going back to an older version is asked about.</summary>
    private static Outcome Pulled(Outcome outcome, InstalledProduct installed, string reason)
    {
        var (current, next) = (installed.Current.Version, outcome.Plan?.Record.Current.Version);
        var question = next is { } version && current > version
            ? $"{installed.Id} {current} was pulled: {reason}. Go back to {version}?" : null;
        return outcome with { Reason = reason, Question = question };
    }
}
