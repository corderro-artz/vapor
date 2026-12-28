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
    private readonly Reconcile _reconcile;
    private readonly Func<CancellationToken, Task<IDisposable>> _lock;
    private readonly Log _log;

    internal AppInstaller(Records records, Downloader downloader, AppPlanner planner, Workshop workshop, Reconcile reconcile,
        Func<CancellationToken, Task<IDisposable>> takeLock, Log log)
    {
        (_records, _downloader, _planner, _workshop) = (records, downloader, planner, workshop);
        (_reconcile, _lock, _log) = (reconcile, takeLock, log);
    }

    /// <summary>For the tests, which stop here as a power cut would.</summary>
    internal Action<string> Reached { get; init; } = _ => { };

    /// <summary>Makes again what is missing of an installed app.</summary>
    public async Task MendAsync(InstalledProduct product, CancellationToken stop)
    {
        try
        {
            using var held = await _lock(stop).ConfigureAwait(false);
            _reconcile.Run();
            if (_records.Find(product.Source, product.Id)?.Product is { } current) Finish(current);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ProblemException(Problem.Disk with { Detail = error.Message }, error);
        }
    }

    public async Task InstallAsync(InstallRequest request, InstallPlan plan, Consent consent, IProgress<StageProgress> progress,
        CancellationToken stop)
    {
        _log.Keep();
        try
        {
            using var held = await _lock(stop).ConfigureAwait(false);
            _reconcile.Run();
            _planner.LookAgain(request, plan, consent);
            Reached("lock");
            await PrepareAsync(plan, consent, progress, stop).ConfigureAwait(false);
            Reached("record");
            progress.Report(new(Stage.Finish));
            Finish(plan.Record);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ProblemException(Problem.Disk with { Detail = error.Message }, error);
        }
    }

    private async Task PrepareAsync(InstallPlan plan, Consent consent, IProgress<StageProgress> progress, CancellationToken stop)
    {
        _log.Add($"Getting {plan.Download.Url} with SHA-256 {plan.Download.Hash}");
        progress.Report(new(Stage.Download, 0, plan.Download.Size));
        var archive = await _downloader.FetchAsync(plan.Download, consent.Offline,
            new StageBytes(Stage.Download, plan.Download.Size, progress), stop).ConfigureAwait(false);
        Reached("download");
        _workshop.Build(plan, archive, progress, Reached, stop);
        // From here on a stop changes nothing any more: the few moments that are left finish the install.
        foreach (var clash in plan.Clashes.Where(clash => clash.Product is not null))
        {
            _log.Add($"Taking the command {clash.Command} from {clash.Product}");
            _records.Drop(clash.Command, plan.Record.FullName);
        }
        _records.Write(plan.Record);
        _log.Add($"Wrote the record of {plan.Record.FullName} {plan.Record.Current.Version}");
    }

    private void Finish(InstalledProduct product)
    {
        var problems = _reconcile.Finish(product);
        if (problems.Count == 0) return;
        var reasons = problems.Select(problem => $"{problem.Message} {problem.Detail}".TrimEnd());
        throw new ProblemException(Problem.Unfinished with { Detail = string.Join('\n', reasons) });
    }
}
