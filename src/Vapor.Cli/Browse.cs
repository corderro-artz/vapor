using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Safety;
using Vapor.Machine.Sources;

namespace Vapor.Cli;

internal static class Browse
{
    internal static async Task<int> RunAsync(Query query, string? location, bool offline, bool json, bool verbose,
        CancellationToken stop)
    {
        using var client = Source.CreateClient();
        var source = new Source(client, Source.CacheFolder(), TimeProvider.System);
        if (verbose) Console.Error.WriteLine($"Reading {SafeText.Display(location ?? Source.DefaultAddress)}");
        try
        {
            var result = await source.ReadAsync(location, offline, stop).ConfigureAwait(false);
            return result switch
            {
                CatalogSnapshot snapshot => Show(query.Run(snapshot.Catalog), location, snapshot, json),
                Problem problem => Show(new(query.Command, [], problem), location, null, json),
            };
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return Show(new(query.Command, [], Problem.Stopped), location, null, json);
        }
    }

    private static int Show(Result result, string? location, CatalogSnapshot? snapshot, bool json)
    {
        if (snapshot is not null) Diagnostics.Write(snapshot);
        if (result.Error is not null) Console.Error.WriteLine(result.Error.Message);
        if (json) JsonScreen.Write(result, location, snapshot);
        else if (result.Error is null) new TextScreen(AnsiConsole.Console).Write(result);
        return (int)(result.Error?.Exit ?? ExitCode.Done);
    }

    internal static string Platform()
    {
        var system = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
        var cpu = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture;
        return system + "-" + cpu.ToString().ToLowerInvariant();
    }
}
