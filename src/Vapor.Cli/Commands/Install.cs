using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Commands;

internal sealed record InstallOptions(IReadOnlyList<string> Names, bool Prereleases, Allowed Allowed, bool DryRun);

/// <summary>Reads and plans everything first, then asks, and only then changes something.</summary>
internal sealed class Install(Session session, InstallOptions options, InstallScreen screen)
{
    private readonly Planning _planning = new(session.Computer, options.Prereleases);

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
                if (!options.DryRun) await new Changing(session, options.Allowed, screen).CarryOutAsync(outcomes, stop).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            error = Problem.Stopped;
        }
        screen.Show(outcomes, snapshot, error);
        return Outcome.Exit(outcomes.Select(outcome => outcome.Problem), error);
    }
}
