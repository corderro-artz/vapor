using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Machine;
using Vapor.Machine.Kinds;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Commands;

internal sealed record InstallOptions(IReadOnlyList<string> Names, bool Prereleases, bool AllowClash, bool DryRun);

/// <summary>Reads and plans everything first, then asks, and only then changes something. Each product is done on its own.</summary>
internal sealed class Install(Session session, InstallOptions options, InstallScreen screen)
{
    private readonly Planning _planning = new(session.Computer.Planner, options.Prereleases);

    internal async Task<int> RunAsync(CancellationToken stop)
    {
        var outcomes = new List<Outcome>();
        CatalogSnapshot? snapshot = null;
        Problem? error = null;
        try
        {
            var answer = await session.CatalogAsync(Source.Patient, stop).ConfigureAwait(false);
            error = answer is Problem problem ? problem : null;
            if (answer is CatalogSnapshot read)
            {
                snapshot = read;
                outcomes.AddRange(options.Names.Distinct(StringComparer.Ordinal).Select(name => _planning.Plan(read.Catalog, name)));
                if (!options.DryRun) await CarryOutAsync(outcomes, stop).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            error = Problem.Stopped;
        }
        screen.Show(outcomes, snapshot, error);
        return Outcome.Exit(outcomes.Select(outcome => outcome.Problem), error);
    }

    private async Task CarryOutAsync(List<Outcome> outcomes, CancellationToken stop)
    {
        for (var i = 0; i < outcomes.Count && !options.AllowClash; i++) outcomes[i] = Question.Settle(outcomes[i], session.CanAsk);
        var installer = session.Installer();
        for (var i = 0; i < outcomes.Count; i++)
        {
            if (outcomes[i].Problem is null) outcomes[i] = await DoAsync(installer, outcomes[i], stop).ConfigureAwait(false);
        }
    }

    private async Task<Outcome> DoAsync(AppInstaller installer, Outcome outcome, CancellationToken stop)
    {
        try
        {
            if (outcome.There is { } there) await installer.MendAsync(there.Installed, stop).ConfigureAwait(false);
            if (outcome.Plan is not { } plan) return outcome;
            using var progress = screen.Start(plan);
            await installer.InstallAsync(outcome.Request!, plan, new(options.AllowClash, session.Offline), progress, stop).ConfigureAwait(false);
            progress.Complete();
            return outcome with { IsDone = true };
        }
        // The one place where a problem from deep inside comes out.
        catch (ProblemException error)
        {
            session.Log.Add(error);
            return outcome with { Problem = error.Problem };
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return outcome with { Problem = Problem.Stopped };
        }
    }
}
