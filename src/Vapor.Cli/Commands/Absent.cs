using Vapor.Core;
using Vapor.Core.Catalog;

namespace Vapor.Cli.Commands;

/// <summary>Why a product that isn't installed can't be changed.</summary>
internal static class Absent
{
    internal static Outcome Of(Catalog? catalog, string name)
    {
        if (name.Contains('@', StringComparison.Ordinal))
            return new(name) { Problem = Problem.WrongUse with { Detail = $"vapor install {name} changes to a version." } };
        if (catalog is null || Names.Find(catalog, name) is not Found found) return new(name) { Problem = Problem.NoProduct };
        var product = found.Product;
        var problem = product.Kind == Kind.Library
            ? Problem.IsLibrary with { Detail = $"vapor add {product.Id}" }
            : Problem.NotInstalled with { Detail = $"vapor install {product.Id}" };
        return new($"{catalog.Name}/{product.Id}") { Problem = problem };
    }

    /// <summary>A damaged record is only mended by installing again.</summary>
    internal static Problem Explain(Problem problem, ProductId id) =>
        problem == Problem.DamagedRecord ? problem with { Detail = $"vapor install {id} mends it." } : problem;
}
