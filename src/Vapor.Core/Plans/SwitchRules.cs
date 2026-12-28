using Vapor.Core.Catalog;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Plans;

/// <summary>Going between the two versions that are on the disk. Neither needs a download.</summary>
public static class SwitchRules
{
    /// <summary>Goes back to the version before. It was asked for, so another product keeps a command that it has now.</summary>
    /// <param name="installed">What is there. It has a version before.</param>
    /// <param name="facts">What is on the computer, for the commands and shortcuts of that version.</param>
    public static Answer<SwitchPlan> RollBack(InstalledProduct installed, InstallFacts facts)
    {
        if (installed.Previous is not { } previous) return Problem.NoPrevious;
        var answer = Switch(installed, facts);
        if (answer is not SwitchPlan plan) return answer;
        if (plan.Clashes.FirstOrDefault(clash => clash.Product is not null) is { } taken)
            return Problem.CommandTaken with { Message = "Another product has a command of that version now.", Detail = $"{taken.Product} has {taken.Command}." };
        // The version left is skipped until a newer one comes out. Going forward again skips nothing.
        var left = installed.Current.Version;
        return plan with { Record = plan.Record with { Skip = left > previous.Version.Version ? left : null } };
    }

    /// <summary>Makes the version before the one in use, and the one in use the one before.</summary>
    public static Answer<SwitchPlan> Switch(InstalledProduct installed, InstallFacts facts)
    {
        if (installed.Previous is not { } previous) return Problem.NoPrevious;
        if (PlanFacts.Refuse(installed.Id, facts) is { } problem) return problem;
        var (shortcuts, skipped) = PlanFacts.Shortcuts(previous.Shortcuts, facts);
        var record = installed with
        {
            Current = previous.Version,
            Commands = previous.Commands,
            Shortcuts = shortcuts,
            Keep = previous.Keep,
            Previous = installed.AsPrevious(),
            Skip = null,
        };
        return new SwitchPlan(record, PlanFacts.Clashes(facts, installed), skipped);
    }
}
