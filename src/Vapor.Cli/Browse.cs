using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Machine.Sources;

namespace Vapor.Cli;

internal static class Browse
{
    internal static async Task<int> RunAsync(Session session, string command, string? argument, CancellationToken stop)
    {
        var records = session.Computer.Records;
        var query = new Query(command, argument, Session.Platform, (source, id) => records.Find(source, id)?.Product?.Current.Version);
        try
        {
            return await session.CatalogAsync(Source.Glance, stop).ConfigureAwait(false) switch
            {
                CatalogSnapshot snapshot => Show(session, query.Run(snapshot.Catalog), snapshot),
                Problem problem => Show(session, new(command, [], problem), null),
            };
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return Show(session, new(command, [], Problem.Stopped), null);
        }
    }

    private static int Show(Session session, Result result, CatalogSnapshot? snapshot)
    {
        if (snapshot is not null) Diagnostics.Write(snapshot);
        if (result.Error is not null) Console.Error.WriteLine(result.Error.Message);
        if (session.Json) JsonScreen.Write(result, session.Location, snapshot);
        else if (result.Error is null) new TextScreen(AnsiConsole.Console).Write(result);
        return (int)(result.Error?.Exit ?? ExitCode.Done);
    }
}
