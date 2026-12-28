using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Kinds;

/// <summary>
/// What every change of an app has in common. Until its record is written nothing has changed, and from then on it
/// is the new version.
/// </summary>
internal sealed class Changes(Records records, Reconcile reconcile, Func<CancellationToken, Task<IDisposable>> takeLock, Log log)
{
    /// <summary>Takes the lock and mends what a stopped run left.</summary>
    internal async Task<IDisposable> LockAsync(CancellationToken stop)
    {
        var held = await takeLock(stop).ConfigureAwait(false);
        reconcile.Run();
        return held;
    }

    /// <param name="plan">What to do.</param>
    /// <param name="again">Makes the plan once more, under the lock.</param>
    /// <param name="consent">What the person allowed.</param>
    /// <param name="reached">For the tests.</param>
    /// <param name="write">Puts the version in place and writes the record.</param>
    /// <param name="stop">Stops the wait for the lock.</param>
    internal async Task RunAsync(Change plan, Func<Answer<Outlook>> again, Consent consent, Action<string> reached,
        Func<Task> write, CancellationToken stop)
    {
        log.Keep();
        try
        {
            using var held = await LockAsync(stop).ConfigureAwait(false);
            Confirm(again(), plan, consent);
            reached("lock");
            await write().ConfigureAwait(false);
            reached("record");
            Finish(plan.Record, reached);
            reconcile.Clear(plan.Record);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ProblemException(Problem.Disk with { Detail = error.Message }, error);
        }
    }

    internal void WriteRecord(Change plan)
    {
        foreach (var clash in plan.Clashes.Where(clash => clash.Product is not null))
        {
            log.Add($"Taking the command {clash.Command} from {clash.Product}");
            records.Drop(clash.Command, plan.Record.FullName);
        }
        records.Write(plan.Record);
        log.Add($"Wrote the record of {plan.Record.FullName} {plan.Record.Current.Version}");
    }

    internal void Finish(InstalledProduct product, Action<string> reached)
    {
        var problems = reconcile.Finish(product, reached);
        if (problems.Count == 0) return;
        var reasons = problems.Select(problem => $"{problem.Message} {problem.Detail}".TrimEnd());
        throw new ProblemException(Problem.Unfinished with { Detail = string.Join('\n', reasons) });
    }

    /// <summary>Another vapor may have changed something between the plan and the lock.</summary>
    private static void Confirm(Answer<Outlook> answer, Change plan, Consent consent)
    {
        if (answer is Problem problem) throw new ProblemException(problem);
        if (answer is not Outlook outlook || ChangeOf(outlook) is not { } now || now.GetType() != plan.GetType()
            || !RecordFormat.Write(now.Record).AsSpan().SequenceEqual(RecordFormat.Write(plan.Record)))
            throw new ProblemException(Problem.Changed);
        if (!consent.AllowClash && now.Clashes.Except(plan.Clashes).FirstOrDefault() is { } clash)
            throw new ProblemException(Problem.CommandTaken with { Detail = clash.Command });
    }

    private static Change? ChangeOf(Outlook outlook) => outlook switch
    {
        InstallPlan plan => plan,
        SwitchPlan plan => plan,
        AlreadyInstalled => null,
    };
}
