using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Versions;

namespace Vapor.Cli.Commands;

internal sealed record Result(string Command, IReadOnlyList<Item> Items, Problem? Error = null);

internal sealed record Item(string Source, Product Product, string Platform, SemVersion? Requested = null)
{
    internal SemVersion? Installed { get; init; }
    internal SemVersion? Newest => Product.Newest(Platform);
    internal IEnumerable<Release> Versions => Requested is { } version
        ? Product.Versions.Where(r => r.Version == version)
        : Product.Versions.Take(5);
}

/// <param name="Command">The word people type.</param>
/// <param name="Argument">What comes after it.</param>
/// <param name="Platform">This computer.</param>
/// <param name="Installed">The version of a product that is here.</param>
internal sealed record Query(string Command, string? Argument, string Platform, Func<string, ProductId, SemVersion?> Installed)
{
    internal Result Run(Catalog catalog) => Command switch
    {
        "search" => Search(catalog, Argument!),
        "info" => Info(catalog, Argument!),
        _ => new(Command, catalog.Products.Select(p => ItemOf(catalog, p)).ToArray()),
    };

    private Result Search(Catalog catalog, string text)
    {
        var items = catalog.Products.Where(p => p.Id.ToString().Contains(text, StringComparison.OrdinalIgnoreCase)
            || p.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
            || p.Summary.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Select(p => ItemOf(catalog, p)).ToArray();
        return items.Length == 0 ? new(Command, [], Problem.NoProduct) : new(Command, items);
    }

    private Result Info(Catalog catalog, string name) => Names.Find(catalog, name) switch
    {
        Problem problem => new(Command, [], problem),
        Found found => found.Version is { } version && !Exists(found.Product, version)
            ? new(Command, [], Problem.NoVersion)
            : new(Command, [ItemOf(catalog, found.Product) with { Requested = found.Version }]),
    };

    private static bool Exists(Product product, SemVersion version) =>
        product.Versions.Any(release => release.Version == version) || product.Pulled.ContainsKey(version);

    private Item ItemOf(Catalog catalog, Product product) =>
        new(catalog.Name, product, Platform) { Installed = Installed(catalog.Name, product.Id) };
}
