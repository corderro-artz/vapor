using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Commands;

/// <summary>Goes back to the version before, which is on the disk. That needs no network.</summary>
internal sealed class Rollback(Session session, string name, bool yes, InstallScreen progress, ChangeScreen screen)
{
    private CatalogSnapshot? _snapshot;

    internal async Task<int> RunAsync(CancellationToken stop)
    {
        var outcomes = new List<Outcome>();
        Problem? error = null;
        try
        {
            outcomes.Add(await PlanAsync(stop).ConfigureAwait(false));
            var changing = new Changing(session, new(false, yes), progress);
            await changing.CarryOutAsync(outcomes, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            error = Problem.Stopped;
        }
        screen.Show("rollback", outcomes, session, _snapshot, error);
        return Outcome.Exit(outcomes.Select(outcome => outcome.Problem), error);
    }

    private async Task<Outcome> PlanAsync(CancellationToken stop)
    {
        var entries = session.Computer.Records.All();
        if (Names.Match(name, [.. entries.Select(entry => entry.FullName)]) is not { } here)
        {
            await ReadCatalogAsync(stop).ConfigureAwait(false);
            return Absent.Of(_snapshot?.Catalog, name);
        }
        var outcome = Back(entries.Single(entry => entry.FullName == here));
        if (outcome.Plan is null) return outcome;
        // The catalog is only asked whether the version to go back to was pulled.
        await ReadCatalogAsync(stop).ConfigureAwait(false);
        return Planning.Warn(outcome, _snapshot?.Catalog);
    }

    private Outcome Back(Entry entry)
    {
        var (source, id, planner) = (entry.Source, entry.Id, session.Computer.Planner);
        var outcome = new Outcome(entry.FullName) { Before = entry.Product, Verb = "rolled-back", Again = () => planner.LookBack(source, id) };
        return planner.LookBack(source, id) switch
        {
            Problem problem => outcome with { Problem = Absent.Explain(problem, id) },
            Outlook outlook => Planning.With(outcome, outlook),
        };
    }

    private async Task ReadCatalogAsync(CancellationToken stop)
    {
        if (await session.CatalogAsync(Source.Glance, stop).ConfigureAwait(false) is CatalogSnapshot read) _snapshot = read;
    }
}
