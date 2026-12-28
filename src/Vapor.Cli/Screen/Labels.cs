using Vapor.Cli.Commands;
using Vapor.Core.Catalog;

namespace Vapor.Cli.Screen;

internal static class Labels
{
    internal static string Detail(Item item)
    {
        var product = item.Product;
        if (product.Kind == Kind.Web) return product.Pwa is null ? "Opens in your browser" : "Installs through your browser";
        if (item.Installed is { } installed) return installed == item.Newest ? "installed" : $"{installed} installed";
        if (item.Newest is not { } newest) return Platforms(product);
        return product.Versions.First(r => r.Version == newest) switch
        {
            AppRelease app => item.Platform == "win-arm64" && !app.Downloads.ContainsKey(item.Platform)
                ? "Using win-x64" : product.Summary,
            LibraryRelease library => string.Join(", ", library.Packages.Select(p => p.Registry == "nuget" ? ".NET" : "npm")
                .Distinct().Order(StringComparer.Ordinal)),
            ThemeRelease theme => string.Join(", ", theme.Downloads.Keys.Select(k => k == "zed" ? "Zed" : "VS Code")),
        };
    }

    internal static bool UsesFallback(Item item) => item.Platform == "win-arm64" && item.Product.Versions
        .OfType<AppRelease>().Any(r => r.Version == item.Newest && !r.Downloads.ContainsKey(item.Platform));

    internal static string Platforms(Product product)
    {
        var systems = product.Versions.OfType<AppRelease>().SelectMany(r => r.Downloads.Keys).Distinct().Order(StringComparer.Ordinal);
        var names = string.Join(", ", systems);
        return names.Length == 0 ? "No available version" : "Available for " + names;
    }
}
