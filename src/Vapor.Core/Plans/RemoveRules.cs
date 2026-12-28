using Vapor.Core.Catalog;

namespace Vapor.Core.Plans;

/// <summary>What a removal says about a product that vapor has nothing of.</summary>
public static class RemoveRules
{
    /// <summary>Why there is nothing for vapor to remove, or null when it just isn't installed.</summary>
    public static Problem? Refusal(Product product) => product.Kind switch
    {
        // A library belongs to a project, so the person removes it there.
        Kind.Library => Problem.IsLibrary with { Detail = Lines(product) },
        Kind.Web => Problem.KindNotYet with { Message = "This vapor can't remove this kind of product yet." },
        _ => null,
    };

    private static string Lines(Product product)
    {
        var release = product.Versions.OfType<LibraryRelease>().OrderByDescending(release => release.Version).FirstOrDefault();
        return string.Join('\n', release?.Packages.Select(package => package.Registry == "nuget"
            ? $"dotnet remove package {package.Name}" : $"npm uninstall {package.Name}") ?? []);
    }
}
