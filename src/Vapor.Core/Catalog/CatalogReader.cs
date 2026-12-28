using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Vapor.Core.Versions;

namespace Vapor.Core.Catalog;

public static class CatalogReader
{
    public static Answer<Catalog> Read(IReadOnlyDictionary<string, byte[]> files)
    {
        if (!files.TryGetValue("catalog.json", out var bytes)) return Problem.MissingCatalog;
        var header = ReadFile(bytes, CatalogJson.Default.HeaderFile);
        if (header is Problem problem) return problem;
        if (header is not HeaderFile info || !Checks.Header(info)) return Problem.InvalidCatalog;

        var notices = new List<Notice>();
        var products = new List<Product>();
        var groups = files.Keys.Where(IsProductFile).GroupBy(path => path.Split('/')[1], StringComparer.Ordinal);
        foreach (var group in groups.OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var path = $"packages/{group.Key}/about.json";
            var result = ReadProduct(info.Name, group, files, notices);
            if (result is Product product) products.Add(product);
            if (result is Problem failure) notices.Add(new(path, failure));
        }

        return new Catalog(info.Name, info.Title, info.Homepage,
            products.OrderBy(p => p.Kind).ThenBy(p => p.Id.ToString(), StringComparer.Ordinal).ToArray(), notices);
    }

    public static bool IsProductFile(string path) =>
        path.StartsWith("packages/", StringComparison.Ordinal) && path.EndsWith(".json", StringComparison.Ordinal)
        && path.Count(c => c == '/') == 2;

    private static Answer<Product> ReadProduct(string source, IGrouping<string, string> group,
        IReadOnlyDictionary<string, byte[]> files, List<Notice> notices)
    {
        var path = $"packages/{group.Key}/about.json";
        if (!files.TryGetValue(path, out var bytes)) return Problem.MissingAbout;
        var result = ReadFile(bytes, CatalogJson.Default.AboutFile);
        if (result is Problem problem) return problem;
        if (result is not AboutFile info || !Checks.About(info, group.Key)) return Problem.InvalidProduct;
        if (source != "vaporsoft" && info.Id is "vapor" or "vaporsoft") return Problem.ReservedId;

        var pulled = Pulled(info, files);
        if (pulled is null) return Problem.InvalidProduct;
        var versions = ReadVersions(info, group, files, notices);
        return new Product(ProductId.Parse(info.Id)!.Value, Checks.KindOf(info.Kind), info.Name, info.Summary,
            info.Publisher, info.License, info.Repo, info.Homepage, info.Url, info.Pwa, pulled, versions);
    }

    private static Dictionary<SemVersion, string>? Pulled(AboutFile info, IReadOnlyDictionary<string, byte[]> files)
    {
        var pulled = new Dictionary<SemVersion, string>();
        foreach (var (number, reason) in info.Pulled ?? [])
        {
            if (SemVersion.Parse(number) is not { } version || !Checks.Reason(reason)
                || !files.ContainsKey($"packages/{info.Id}/{number}.json")) return null;
            pulled.Add(version, reason);
        }

        return pulled;
    }

    private static Release[] ReadVersions(AboutFile info, IGrouping<string, string> group,
        IReadOnlyDictionary<string, byte[]> files, List<Notice> notices)
    {
        var versions = new List<Release>();
        foreach (var file in group.Where(p => !p.EndsWith("/about.json", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            var release = ReleaseReader.Read(info.Kind, file, files[file], notices);
            if (release is Release valid) versions.Add(valid);
            if (release is Problem failure) notices.Add(new(file, failure));
        }
        return versions.OrderByDescending(r => r.Version).ToArray();
    }

    internal static Answer<T> ReadFile<T>(byte[] bytes, JsonTypeInfo<T> type) where T : CatalogFile
    {
        try
        {
            using var document = JsonDocument.Parse(bytes);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("format", out var format)
                || format.ValueKind != JsonValueKind.Number || !format.TryGetInt32(out var number))
                return Problem.InvalidFile;
            if (number != 1) return Problem.NewerFormat;
            if (HasNull(root)) return Problem.InvalidFile;
            return root.Deserialize(type) is { } data ? data : Problem.InvalidFile;
        }
        catch (JsonException)
        {
            return Problem.InvalidFile;
        }
        catch (InvalidOperationException)
        {
            // An unpaired UTF-16 escape cannot be read as a string.
            return Problem.InvalidFile;
        }
    }

    // A missing optional property is allowed. An explicit null is never a format 1 value.
    private static bool HasNull(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => true,
        JsonValueKind.Object => value.EnumerateObject().Any(p => !p.NameEquals("$schema") && HasNull(p.Value)),
        JsonValueKind.Array => value.EnumerateArray().Any(HasNull),
        _ => false,
    };
}
