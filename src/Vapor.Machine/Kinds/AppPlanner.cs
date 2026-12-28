using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Kinds;

/// <summary>Reads what is on the computer and lets the rules decide. It changes nothing.</summary>
public sealed class AppPlanner
{
    private readonly Records _records;
    private readonly AppFacts _facts;

    internal AppPlanner(Records records, AppFacts facts) => (_records, _facts) = (records, facts);

    /// <summary>Says what there is to do.</summary>
    public Answer<Outlook> Look(InstallRequest request)
    {
        var entry = _records.Find(request.Source, request.Product.Id);
        // Only a damaged record is mended by installing again.
        if (entry?.Problem is { } problem && problem != Problem.DamagedRecord) return problem;
        return InstallRules.Choose(request, entry?.Product) switch
        {
            Problem no => no,
            Choice choice => choice switch
            {
                AlreadyInstalled there => new Outlook(there),
                NewApp app => Plan(request, app),
            },
        };
    }

    private Answer<Outlook> Plan(InstallRequest request, NewApp app) =>
        InstallRules.Plan(request, app, _facts.Gather($"{request.Source}/{request.Product.Id}", app.Release)) switch
        {
            Problem problem => problem,
            InstallPlan plan => new Outlook(plan),
        };

    /// <summary>Another vapor may have changed something between the plan and the lock.</summary>
    internal void LookAgain(InstallRequest request, InstallPlan plan, Consent consent)
    {
        var answer = Look(request);
        if (answer is Problem problem) throw new ProblemException(problem);
        if (answer is not Outlook outlook || outlook is not InstallPlan now
            || !RecordFormat.Write(now.Record).AsSpan().SequenceEqual(RecordFormat.Write(plan.Record)))
            throw new ProblemException(Problem.Changed);
        if (!consent.AllowClash && now.Clashes.Except(plan.Clashes).FirstOrDefault() is { } clash)
            throw new ProblemException(Problem.CommandTaken with { Detail = clash.Command });
    }
}
