using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Kinds;

/// <param name="Version">The version of vapor that is in place afterwards.</param>
/// <param name="Steps">What was done, or would be.</param>
/// <param name="Left">The command vapor, when something else keeps it.</param>
/// <param name="ByHand">The line a person has to add for the PATH.</param>
public sealed record SetupReport(SemVersion Version, IReadOnlyList<SetupStep> Steps, Clash? Left, string? ByHand);

/// <summary>Makes what the computer has and what the records say the same, and puts vapor itself in place.</summary>
public sealed class SelfSetup
{
    private readonly Records _records;
    private readonly SetupPlanner _planner;
    private readonly Placement _placement;
    private readonly Reconcile _reconcile;
    private readonly Mender _mender;
    private readonly Func<CancellationToken, Task<IDisposable>> _lock;
    private readonly Log _log;

    internal SelfSetup(Records records, SetupPlanner planner, Placement placement, Reconcile reconcile, Mender mender,
        Func<CancellationToken, Task<IDisposable>> takeLock, Log log) =>
        (_records, _planner, _placement, _reconcile, _mender, _lock, _log) = (records, planner, placement, reconcile, mender, takeLock, log);

    /// <summary>Says what there is to do, and changes nothing.</summary>
    public Answer<SetupReport> Look(SetupRequest request)
    {
        var (planned, links) = (_planner.Plan(request), Broken());
        return planned switch
        {
            Problem problem => problem,
            SetupTodo todo => new SetupReport(todo.Version, [.. todo.Steps, .. links.Select(Step)], todo.Vapor?.Left, null),
        };
    }

    public async Task<SetupReport> RunAsync(SetupRequest request, CancellationToken stop)
    {
        _log.Keep();
        try
        {
            using var held = await _lock(stop).ConfigureAwait(false);
            var todo = _planner.Plan(request) switch
            {
                SetupTodo found => found,
                Problem problem => throw new ProblemException(problem),
            };
            var links = Broken();
            stop.ThrowIfCancellationRequested();
            _reconcile.Run();
            if (todo.Vapor is { } vapor) _placement.Place(request.Self, vapor);
            foreach (var (product, folder) in links) _mender.Link(product, folder);
            var byHand = request.Path ? _mender.AddToPath() : null;
            return new(todo.Version, [.. todo.Steps, .. links.Select(Step)], todo.Vapor?.Left, byHand);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ProblemException(Problem.Disk with { Detail = error.Message }, error);
        }
    }

    private static SetupStep Step((InstalledProduct Product, SafePath Folder) link) =>
        new(SetupWork.Link, $"{link.Product.FullName} {link.Folder}");

    /// <summary>The kept folders that a version no longer leads to.</summary>
    private (InstalledProduct Product, SafePath Folder)[] Broken() =>
        [.. from product in _records.All().Select(entry => entry.Product).OfType<InstalledProduct>()
            from folder in product.Keep
            where !_mender.IsLinked(product, folder)
            select (product, folder)];
}
