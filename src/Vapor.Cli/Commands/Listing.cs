using Spectre.Console;
using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Versions;
using Vapor.Machine.Installed;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Commands;

/// <summary>One installed product, and what there is to know about it.</summary>
/// <param name="Name">The catalog and the product.</param>
/// <param name="Kind">Null when the record can't be read.</param>
/// <param name="Version">The same.</param>
/// <param name="Newest">A newer version, if there is one.</param>
/// <param name="Note">A word for scripts, which never changes its meaning.</param>
/// <param name="Pulled">Why this version was pulled, if it was.</param>
internal sealed record Row(string Name, Kind? Kind, SemVersion? Version, SemVersion? Newest = null, string? Note = null, string? Pulled = null);

internal static class Listing
{
    internal static async Task<int> RunAsync(Session session, CancellationToken stop)
    {
        CatalogSnapshot? snapshot = null;
        var entries = session.Computer.Records.All();
        try
        {
            var answer = await session.CatalogAsync(Source.Glance, stop).ConfigureAwait(false);
            if (answer is CatalogSnapshot read) snapshot = read;
            if (answer is Problem problem) Console.Error.WriteLine($"{problem.Message} vapor can't tell whether there is news.");
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            Console.Error.WriteLine(Problem.Stopped.Message);
            return (int)ExitCode.Stopped;
        }
        if (snapshot is not null) Diagnostics.Write(snapshot);
        var rows = entries.Select(entry => Describe(entry, snapshot?.Catalog)).ToArray();
        if (session.Json) JsonScreen.Write(rows, session.Location, snapshot);
        else new ListScreen(AnsiConsole.Console).Write(rows);
        return (int)ExitCode.Done;
    }

    internal static Row Describe(Entry entry, Catalog? catalog) => entry.Product is { } installed
        ? Describe(installed, catalog)
        : new(entry.FullName, null, null, Note: entry.Problem?.Code);

    private static Row Describe(InstalledProduct installed, Catalog? catalog)
    {
        var row = new Row(installed.FullName, installed.Kind, installed.Current.Version);
        if (catalog is null) return row;
        if (catalog.Name != installed.Source) return row with { Note = "catalog-gone" };
        if (catalog.Products.FirstOrDefault(product => product.Id == installed.Id) is not { } product) return row with { Note = "product-gone" };
        var newer = InstallRules.Newer(product, installed, Session.Platform);
        if (InstallRules.HashChanged(product, installed.Current)) return row with { Newest = newer, Note = Problem.HashChanged.Code };
        if (product.Pulled.TryGetValue(installed.Current.Version, out var reason)) return row with { Newest = newer, Note = "pulled", Pulled = reason };
        return row with { Newest = newer, Note = NewsOf(installed, newer) };
    }

    private static string? NewsOf(InstalledProduct installed, SemVersion? newer) => newer switch
    {
        { } version => InstallRules.IsSkipped(installed, version) ? "rolled-back" : "newer",
        null => null,
    };
}
