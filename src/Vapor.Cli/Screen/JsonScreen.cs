using System.Text.Json;
using System.Text.Json.Serialization;
using Vapor.Cli.Commands;
using Vapor.Core.Catalog;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Screen;

internal sealed record Response(int Format, string Command, bool Ok, View[] Results, bool Override,
    long? AgeSeconds, ErrorView? Error);

internal sealed record ErrorView(string Code, int Exit, string Message);

internal sealed record View(int Format, string Source, string Id, string Kind, string Name, string Summary, string Publisher,
    string License, string? Repo, string? Homepage, string? Url, WebApp? Pwa, Dictionary<string, string>? Pulled,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Newest,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Installed, VersionView[]? Versions)
{
    internal static View From(Item item, bool info)
    {
        var p = item.Product;
        return new(1, item.Source, p.Id.ToString(), p.Kind.ToString().ToLowerInvariant(), p.Name, p.Summary,
            p.Publisher, p.License, p.Repo, p.Homepage, p.Url, p.Pwa,
            p.Pulled.Count == 0 ? null : p.Pulled.ToDictionary(x => x.Key.ToString(), x => x.Value, StringComparer.Ordinal),
            item.Newest?.ToString(), null, info ? item.Versions.Select(VersionView.From).ToArray() : null);
    }
}

internal sealed record VersionView(int Format, string Version, Dictionary<string, DownloadView>? Downloads = null,
    Dictionary<string, string>? Commands = null, Dictionary<string, string>? Shortcuts = null,
    string[]? Keep = null, PackageView[]? Packages = null)
{
    internal static VersionView From(Release release) => release switch
    {
        AppRelease app => new(1, app.Version.ToString(), Files(app.Downloads), Paths(app.Commands), Paths(app.Shortcuts),
            app.Keep.Count == 0 ? null : app.Keep.Select(p => p.ToString()).ToArray()),
        ThemeRelease theme => new(1, theme.Version.ToString(), Files(theme.Downloads)),
        LibraryRelease library => new(1, library.Version.ToString(), Packages: library.Packages
            .Select(p => new PackageView(p.Registry, p.Name, p.Label)).ToArray()),
    };

    private static Dictionary<string, DownloadView> Files(IReadOnlyDictionary<string, Download> downloads) =>
        downloads.ToDictionary(x => x.Key, x => new DownloadView(x.Value.Url, x.Value.Hash.ToString(), x.Value.Size,
            x.Value.Folder?.ToString()), StringComparer.Ordinal);

    private static Dictionary<string, string>? Paths(IReadOnlyDictionary<string, Core.Safety.SafePath> paths) =>
        paths.Count == 0 ? null : paths.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.Ordinal);
}

internal sealed record PackageView(string Registry, string Name, [property: JsonPropertyName("for")] string? Label);

internal sealed record DownloadView(string Url, string Sha256, long Size, string? Folder);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Response))]
#pragma warning disable CA1506 // Generated serialization code brings in the framework types of each result.
internal sealed partial class OutputJson : JsonSerializerContext;
#pragma warning restore CA1506

internal static class JsonScreen
{
    internal static void Write(Result result, string? location, CatalogSnapshot? snapshot)
    {
        var items = result.Items.Select(i => View.From(i, result.Command == "info")).ToArray();
        var error = result.Error is { } p ? new ErrorView(p.Code, (int)p.Exit, p.Message) : null;
        var age = snapshot?.Age is { } time ? Math.Max(0, (long)time.TotalSeconds) : (long?)null;
        var response = new Response(1, result.Command, error is null, items, location is not null, age, error);
        Console.WriteLine(JsonSerializer.Serialize(response, OutputJson.Default.Response));
    }
}
