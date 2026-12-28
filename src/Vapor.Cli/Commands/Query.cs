using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Versions;

namespace Vapor.Cli.Commands;

internal sealed record Result(string Command, IReadOnlyList<Item> Items, Problem? Error = null);

internal sealed record Item(string Source, Product Product, string Platform, SemVersion? Requested = null)
{
    internal SemVersion? Newest => Product.Newest(Platform);
    internal IEnumerable<Release> Versions => Requested is { } version
        ? Product.Versions.Where(r => r.Version == version)
        : Product.Versions.Take(5);
}

internal sealed record Query(string Command, string? Argument, string Platform)
{
    internal Result Run(Catalog catalog) => Command switch
    {
        "search" => Search(catalog, Argument!),
        "info" => Info(catalog, Argument!),
        _ => new(Command, catalog.Products.Select(p => new Item(catalog.Name, p, Platform)).ToArray()),
    };

    private Result Search(Catalog catalog, string text)
    {
        var items = catalog.Products.Where(p => p.Id.ToString().Contains(text, StringComparison.OrdinalIgnoreCase)
            || p.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
            || p.Summary.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Select(p => new Item(catalog.Name, p, Platform)).ToArray();
        return items.Length == 0 ? new(Command, [], Problem.NoProduct) : new(Command, items);
    }

    private Result Info(Catalog catalog, string name)
    {
        var parts = name.Split('@', 2);
        var id = parts[0];
        var prefix = catalog.Name + "/";
        if (id.StartsWith(prefix, StringComparison.Ordinal)) id = id[prefix.Length..];
        var product = catalog.Products.FirstOrDefault(p => p.Id.ToString() == id);
        if (product is null) return new(Command, [], Problem.NoProduct);
        if (parts.Length == 1) return new(Command, [new(catalog.Name, product, Platform)]);
        if (SemVersion.Parse(parts[1]) is not { } version) return new(Command, [], Problem.NoVersion);
        if (!product.Versions.Any(r => r.Version == version) && !product.Pulled.ContainsKey(version))
            return new(Command, [], Problem.NoVersion);
        return new(Command, [new(catalog.Name, product, Platform, version)]);
    }
}
