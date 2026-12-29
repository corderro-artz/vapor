using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Vapor.Cli.Commands;
using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine.Kinds;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Screen;

internal sealed record Response<T>(int Format, string Command, bool Ok, IReadOnlyList<T> Results, bool Override,
    long? AgeSeconds, ErrorView? Error);

internal sealed record ErrorView(string Code, int Exit, string Message, string? Detail)
{
    internal static ErrorView From(Problem problem) => new(problem.Code, (int)problem.Exit, problem.Message, problem.Detail);
}

/// <summary>What a command did to one product.</summary>
internal sealed record ActionView(string Product, string? Kind, string Action, string? Version,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Previous, string? Newest, string? Pulled,
    string[]? Clashes, string[]? SkippedShortcuts, ErrorView? Error, string? Kept = null, string[]? Todo = null)
{
    internal static ActionView From(SetupReport report, bool check)
    {
        var action = report.Steps.Count == 0 ? "unchanged" : check ? "planned" : "installed";
        var todo = report.Steps.Count == 0 ? null : report.Steps.Select(step => $"{step.Work.ToString().ToLowerInvariant()} {step.Name}").ToArray();
        return new("vaporsoft/vapor", "app", action, report.Version.ToString(), null, null, null,
            report.Left is { } left ? [left.Command] : null, null, null, Todo: todo);
    }

    internal static ActionView From(Outcome outcome) => new(outcome.Name, outcome.Kind?.ToString().ToLowerInvariant(), outcome.Action,
        outcome.Version?.ToString(), outcome.Previous?.ToString(), outcome.There?.Newer?.ToString(), outcome.Reason ?? outcome.There?.Pulled,
        Taken(outcome.Plan), Skipped(outcome.Plan),
        outcome.Problem is { } problem ? ErrorView.From(problem) : null);

    private static string[]? Taken(Change? plan) =>
        plan is { Clashes.Count: > 0 } ? [.. plan.Clashes.Select(clash => clash.Command)] : null;

    private static string[]? Skipped(Change? plan) => plan is { SkippedShortcuts.Count: > 0 } ? [.. plan.SkippedShortcuts] : null;

    internal static ActionView From(Removal removal) => new(removal.Name, removal.Kind?.ToString().ToLowerInvariant(), removal.Action,
        removal.There?.Installed?.Current.Version.ToString(), null, null, null, null, null,
        removal.Problem is { } problem ? ErrorView.From(problem) : null,
        removal is { Purge: true, IsDone: true } ? null : removal.There?.Kept?.Path);
}

/// <summary>One installed product.</summary>
internal sealed record InstalledView(string Product, string? Kind,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Version,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Newest,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Note, string? Pulled)
{
    internal static InstalledView From(Row row) => new(row.Name, row.Kind?.ToString().ToLowerInvariant(), row.Version?.ToString(),
        row.Newest?.ToString(), row.Note, row.Pulled);
}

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
            item.Newest?.ToString(), item.Installed?.ToString(), info ? item.Versions.Select(VersionView.From).ToArray() : null);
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
[JsonSerializable(typeof(Response<View>))]
[JsonSerializable(typeof(Response<ActionView>))]
[JsonSerializable(typeof(Response<InstalledView>))]
#pragma warning disable CA1506 // Generated serialization code brings in the framework types of each result.
internal sealed partial class OutputJson : JsonSerializerContext;
#pragma warning restore CA1506

internal static class JsonScreen
{
    internal static void Write(Result result, string? location, CatalogSnapshot? snapshot) =>
        Write(result.Command, result.Items.Select(i => View.From(i, result.Command == "info")).ToArray(), location, snapshot,
            result.Error, OutputJson.Default.ResponseView);

    internal static void Write(string command, IReadOnlyList<Outcome> outcomes, string? location, CatalogSnapshot? snapshot, Problem? error) =>
        Write(command, outcomes.Select(ActionView.From).ToArray(), location, snapshot, error, OutputJson.Default.ResponseActionView,
            outcomes.All(outcome => outcome.Problem is null));

    internal static void Write(IReadOnlyList<Removal> removals, string? location, CatalogSnapshot? snapshot, Problem? error) =>
        Write("remove", removals.Select(ActionView.From).ToArray(), location, snapshot, error, OutputJson.Default.ResponseActionView,
            removals.All(removal => removal.Problem is null));

    internal static void Write(Answer<SetupReport> answer, bool check, string? location)
    {
        ActionView[] results = answer is SetupReport report ? [ActionView.From(report, check)] : [];
        Write("setup", results, location, null, answer is Problem problem ? problem : null, OutputJson.Default.ResponseActionView);
    }

    internal static void Write(IReadOnlyList<Row> rows, string? location, CatalogSnapshot? snapshot) =>
        Write("list", rows.Select(InstalledView.From).ToArray(), location, snapshot, null, OutputJson.Default.ResponseInstalledView);

    private static void Write<T>(string command, T[] results, string? location, CatalogSnapshot? snapshot, Problem? error,
        JsonTypeInfo<Response<T>> type, bool ok = true)
    {
        var age = snapshot?.Age is { } time ? Math.Max(0, (long)time.TotalSeconds) : (long?)null;
        Console.WriteLine(JsonSerializer.Serialize(new(1, command, ok && error is null, results, location is not null, age,
            error is null ? null : ErrorView.From(error)), type));
    }
}
