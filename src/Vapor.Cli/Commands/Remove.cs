using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Machine;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Commands;

internal sealed record RemoveOptions(IReadOnlyList<string> Names, bool Purge, bool Yes, bool DryRun);

/// <summary>Looks at everything first, then asks, and only then removes. Each product is done on its own.</summary>
internal sealed class Remove(Session session, RemoveOptions options, RemoveScreen screen)
{
    private readonly AppRemover _remover = session.Remover();

    internal async Task<int> RunAsync(CancellationToken stop)
    {
        var removals = new List<Removal>();
        var planning = new RemovalPlanning(session, _remover, options.Names);
        Problem? error = null;
        try
        {
            // vapor can only go after everything else.
            foreach (var name in options.Names.Distinct(StringComparer.Ordinal).OrderBy(name => name is "vapor" or "vaporsoft/vapor"))
                removals.Add(await planning.PlanAsync(name, stop).ConfigureAwait(false) with { Purge = options.Purge });
            if (!options.DryRun) await CarryOutAsync(planning.Known, removals, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            error = Problem.Stopped;
        }
        screen.Show(removals, session, planning.Snapshot, error);
        return Outcome.Exit(removals.Select(removal => removal.Problem), error);
    }

    private async Task CarryOutAsync(IReadOnlyList<string> known, List<Removal> removals, CancellationToken stop)
    {
        // Every question comes before the first change.
        for (var i = 0; i < removals.Count; i++) removals[i] = Question.Settle(removals[i], session.CanAsk, options.Yes);
        for (var i = 0; i < removals.Count; i++)
        {
            // For what is or was here this also clears away what a stopped run left, even with nothing to remove.
            if (removals[i].Problem is null && known.Contains(removals[i].Name)) removals[i] = await DoAsync(removals[i], stop).ConfigureAwait(false);
        }
    }

    private async Task<Removal> DoAsync(Removal removal, CancellationToken stop)
    {
        var (source, id) = RemovalPlanning.Split(removal.Name);
        try
        {
            var was = await _remover.RemoveAsync(source, id, removal.Purge, stop).ConfigureAwait(false);
            return removal with { There = was, IsDone = true };
        }
        // The one place where a problem from deep inside comes out.
        catch (ProblemException error)
        {
            session.Log.Add(error);
            return removal with { Problem = error.Problem };
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return removal with { Problem = Problem.Stopped };
        }
    }
}
