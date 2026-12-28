using System.Text.Json;
using System.Text.Json.Serialization;
using Vapor.Core.Catalog;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Plans;

// These types are confined to this file. They mirror the JSON.
internal sealed record RecordFile
{
    public required int Format { get; init; }
    public required string Source { get; init; }
    public required string Product { get; init; }
    public required string Kind { get; init; }
    public required RecordVersion Current { get; init; }
    public RecordVersion? Previous { get; init; }
    public string? Skip { get; init; }
    public Dictionary<string, string>? Commands { get; init; }
    public Dictionary<string, string>? Shortcuts { get; init; }
    public string[]? Keep { get; init; }
}

internal sealed record RecordVersion(string Version, string Sha256, string Platform);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, AllowDuplicateProperties = false,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(RecordFile))]
#pragma warning disable CA1506 // The JSON generator adds framework types to this empty declaration.
internal sealed partial class RecordJson : JsonSerializerContext;
#pragma warning restore CA1506

/// <summary>A record as the JSON file that keeps it. A value that doesn't fit makes the whole record damaged.</summary>
public static class RecordFormat
{
    public static byte[] Write(InstalledProduct product) => JsonSerializer.SerializeToUtf8Bytes(new RecordFile
    {
        Format = 1,
        Source = product.Source,
        Product = product.Id.ToString(),
        Kind = product.Kind.ToString().ToLowerInvariant(),
        Current = Write(product.Current),
        Previous = product.Previous is { } previous ? Write(previous) : null,
        Skip = product.Skip?.ToString(),
        Commands = Write(product.Commands),
        Shortcuts = Write(product.Shortcuts),
        Keep = product.Keep.Count == 0 ? null : [.. product.Keep.Select(path => path.ToString())],
    }, RecordJson.Default.RecordFile);

    private static RecordVersion Write(InstalledVersion version) =>
        new(version.Version.ToString(), version.Hash.ToString(), version.Platform);

    private static Dictionary<string, string>? Write(IReadOnlyDictionary<string, SafePath> paths) =>
        paths.Count == 0 ? null : paths.ToDictionary(item => item.Key, item => item.Value.ToString(), StringComparer.Ordinal);

    public static Answer<InstalledProduct> Read(byte[] bytes) => CatalogReader.ReadFile(bytes, RecordJson.Default.RecordFile) switch
    {
        RecordFile file => Read(file) is { } product ? product : Problem.DamagedRecord,
        Problem problem => problem == Problem.NewerFormat ? problem : Problem.DamagedRecord,
    };

    private static InstalledProduct? Read(RecordFile file)
    {
        if (ProductId.Parse(file.Source) is not { } source || ProductId.Parse(file.Product) is not { } id) return null;
        if (file.Kind != "app" || Read(file.Current) is not { } current) return null;
        var product = new InstalledProduct(source.ToString(), id, Kind.App, current, null, null,
            new Dictionary<string, SafePath>(), new Dictionary<string, SafePath>(), []);
        return WithVersions(product, file) is { } versions ? WithFiles(versions, file) : null;
    }

    private static InstalledProduct? WithVersions(InstalledProduct product, RecordFile file)
    {
        var previous = file.Previous is null ? null : Read(file.Previous);
        var skip = SemVersion.Parse(file.Skip);
        var damaged = (file.Previous is not null && previous is null) || (file.Skip is not null && skip is null);
        return damaged ? null : product with { Previous = previous, Skip = skip };
    }

    private static InstalledProduct? WithFiles(InstalledProduct product, RecordFile file)
    {
        if (Programs.ReadMap(file.Commands, false) is not { } commands) return null;
        if (Programs.ReadMap(file.Shortcuts, true) is not { } shortcuts) return null;
        return Programs.KeptFolders(file.Keep, commands.Values.Concat(shortcuts.Values)) is { } keep
            ? product with { Commands = commands, Shortcuts = shortcuts, Keep = keep } : null;
    }

    private static InstalledVersion? Read(RecordVersion file) =>
        SemVersion.Parse(file.Version) is { } version && Sha256.Parse(file.Sha256) is { } hash && Releases.IsPlatform(file.Platform)
            ? new(version, hash, file.Platform) : null;
}
