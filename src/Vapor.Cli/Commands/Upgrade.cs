using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Commands;

internal sealed record UpgradeOptions(IReadOnlyList<string> Names, bool Prereleases, Allowed Allowed, bool DryRun);

/// <summary>Moves products to their newest version, beside the one in use.</summary>
internal sealed class Upgrade(Session session, UpgradeOptions options, InstallScreen progress, ChangeScreen screen)
{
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
                outcomes.AddRange(new UpgradePlanning(session.Computer, read.Catalog, options.Prereleases).Plan(options.Names));
                if (!options.DryRun) await new Changing(session, options.Allowed, progress).CarryOutAsync(outcomes, stop).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            error = Problem.Stopped;
        }
        screen.Show("upgrade", outcomes, session, snapshot, error);
        return Outcome.Exit(outcomes.Select(outcome => outcome.Problem), error);
    }
}
