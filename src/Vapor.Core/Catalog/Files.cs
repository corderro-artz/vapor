using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vapor.Core.Catalog;

// These types are confined to the reader. The editor's schema hint has no meaning to vapor.
internal record CatalogFile
{
    [JsonPropertyName("$schema")]
    public JsonElement Schema { get; init; }
    public required int Format { get; init; }
}

internal sealed record HeaderFile : CatalogFile
{
    public required string Name { get; init; }
    public required string Title { get; init; }
    public string? Homepage { get; init; }
}

internal sealed record AboutFile : CatalogFile
{
    public required string Id { get; init; }
    public required string Kind { get; init; }
    public required string Name { get; init; }
    public required string Summary { get; init; }
    public required string Publisher { get; init; }
    public required string License { get; init; }
    public string? Repo { get; init; }
    public string? Homepage { get; init; }
    public string? Url { get; init; }
    public WebApp? Pwa { get; init; }
    public Dictionary<string, string>? Pulled { get; init; }
}

internal record VersionFile : CatalogFile
{
    public required string Version { get; init; }
}

internal sealed record AppFile : VersionFile
{
    public required Dictionary<string, AppDownload> Downloads { get; init; }
    public Dictionary<string, string>? Commands { get; init; }
    public Dictionary<string, string>? Shortcuts { get; init; }
    public string[]? Keep { get; init; }
}

internal sealed record LibraryFile : VersionFile
{
    public required PackageFile[] Packages { get; init; }
}

internal sealed record ThemeFile : VersionFile
{
    public required Dictionary<string, ThemeDownload> Downloads { get; init; }
}

internal record ThemeDownload
{
    public required string Url { get; init; }
    public required string Sha256 { get; init; }
    public required long Size { get; init; }
}

internal sealed record AppDownload : ThemeDownload
{
    public string? Folder { get; init; }
}

internal sealed record PackageFile
{
    public required string Registry { get; init; }
    public required string Name { get; init; }
    [JsonPropertyName("for")]
    public string? Label { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, AllowDuplicateProperties = false,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(HeaderFile))]
[JsonSerializable(typeof(AboutFile))]
[JsonSerializable(typeof(AppFile))]
[JsonSerializable(typeof(LibraryFile))]
[JsonSerializable(typeof(ThemeFile))]
#pragma warning disable CA1506 // The JSON generator adds framework types for each file to this empty declaration.
internal sealed partial class CatalogJson : JsonSerializerContext;
#pragma warning restore CA1506
