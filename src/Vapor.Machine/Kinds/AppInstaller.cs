using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Downloads;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Kinds;

/// <summary>What the person allowed.</summary>
public sealed record Consent(bool AllowClash, bool Offline);

/// <summary>Installs an app. Until its record is written nothing has changed, and from then on it is installed.</summary>
public sealed class AppInstaller
{
    private readonly Records _records;
    private readonly Downloader _downloader;
    private readonly AppPlanner _planner;
    private readonly Workshop _workshop;
    private readonly Changes _changes;
    private readonly Log _log;

    internal AppInstaller(Records records, Downloader downloader, AppPlanner planner, Workshop workshop, Changes changes, Log log) =>
        (_records, _downloader, _planner, _workshop, _changes, _log) = (records, downloader, planner, workshop, changes, log);

    /// <summary>For the tests, which stop here as a power cut would.</summary>
    internal Action<string> Reached { get; init; } = _ => { };

    /// <summary>Makes again what is missing of an installed app.</summary>
    public async Task MendAsync(InstalledProduct product, CancellationToken stop)
    {
        try
        {
            using var held = await _changes.LockAsync(stop).ConfigureAwait(false);
            if (_records.Find(product.Source, product.Id)?.Product is { } current) _changes.Finish(current, Reached);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ProblemException(Problem.Disk with { Detail = error.Message }, error);
        }
    }

    public Task InstallAsync(InstallRequest request, InstallPlan plan, Consent consent, IProgress<StageProgress> progress,
        CancellationToken stop) => _changes.RunAsync(plan, () => _planner.Look(request), consent, Reached, async () =>
        {
            await PrepareAsync(plan, consent, progress, stop).ConfigureAwait(false);
            progress.Report(new(Stage.Finish));
        }, stop);

    /// <summary>Goes to the version before, which is on the disk.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="again">Makes the plan once more, under the lock.</param>
    /// <param name="consent">What the person allowed.</param>
    /// <param name="stop">Stops the wait for the lock.</param>
    public Task SwitchAsync(SwitchPlan plan, Func<Answer<Outlook>> again, Consent consent, CancellationToken stop) =>
        _changes.RunAsync(plan, again, consent, Reached, () =>
        {
            _changes.WriteRecord(plan);
            return Task.CompletedTask;
        }, stop);

    private async Task PrepareAsync(InstallPlan plan, Consent consent, IProgress<StageProgress> progress, CancellationToken stop)
    {
        _log.Add($"Getting {plan.Download.Url} with SHA-256 {plan.Download.Hash}");
        progress.Report(new(Stage.Download, 0, plan.Download.Size));
        var archive = await _downloader.FetchAsync(plan.Download, consent.Offline,
            new StageBytes(Stage.Download, plan.Download.Size, progress), stop).ConfigureAwait(false);
        Reached("download");
        _workshop.Build(plan, archive, progress, Reached, stop);
        // From here on a stop changes nothing any more: the few moments that are left finish the install.
        _changes.WriteRecord(plan);
    }
}
