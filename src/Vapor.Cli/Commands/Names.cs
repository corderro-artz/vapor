using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Versions;

namespace Vapor.Cli.Commands;

internal sealed record Found(Product Product, SemVersion? Version);

/// <summary>What people type: nfty, vaporsoft/nfty or nfty@2.12.0.</summary>
internal static class Names
{
    /// <summary>
    /// The one of these that a name means, or null. A name without a catalog is the vaporsoft one, or else the only
    /// one there is.
    /// </summary>
    /// <param name="name">What the person typed.</param>
    /// <param name="here">Products as source/product.</param>
    internal static string? Match(string name, IReadOnlyList<string> here)
    {
        if (name.Contains('/', StringComparison.Ordinal)) return here.Contains(name) ? name : null;
        var named = here.Where(product => product.EndsWith("/" + name, StringComparison.Ordinal)).ToArray();
        return named.Contains("vaporsoft/" + name) ? "vaporsoft/" + name : named.Length == 1 ? named[0] : null;
    }

    internal static Answer<Found> Find(Catalog catalog, string name)
    {
        var parts = name.Split('@', 2);
        var id = parts[0];
        var prefix = catalog.Name + "/";
        if (id.StartsWith(prefix, StringComparison.Ordinal)) id = id[prefix.Length..];
        var product = catalog.Products.FirstOrDefault(p => p.Id.ToString() == id);
        if (product is null) return Problem.NoProduct;
        if (parts.Length == 1) return new Found(product, null);
        return SemVersion.Parse(parts[1]) is { } version ? new Found(product, version) : Problem.NoVersion;
    }
}
