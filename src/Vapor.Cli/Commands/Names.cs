using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Versions;

namespace Vapor.Cli.Commands;

internal sealed record Found(Product Product, SemVersion? Version);

/// <summary>What people type: nfty, vaporsoft/nfty or nfty@2.12.0.</summary>
internal static class Names
{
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
