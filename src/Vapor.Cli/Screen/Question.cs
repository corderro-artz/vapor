using Vapor.Cli.Commands;
using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Core.Safety;

namespace Vapor.Cli.Screen;

internal static class Question
{
    /// <summary>
    /// A command that something else has takes a yes from a person or --allow-clash, because a catalog could name its
    /// command git. Anything else that is asked takes a yes from a person or --yes.
    /// </summary>
    internal static Outcome Settle(Outcome outcome, bool canAsk, bool allowClash, bool yes)
    {
        if (outcome.Problem is not null) return outcome;
        if (outcome.Question is { } question && !yes && !(canAsk && Ask(question)))
            return outcome with { Problem = Problem.NotConfirmed with { Detail = question } };
        var refused = allowClash ? null : outcome.Plan?.Clashes.FirstOrDefault(clash => !canAsk || !Ask(clash));
        return refused is null ? outcome : outcome with { Problem = Problem.CommandTaken with { Detail = Describe(refused) } };
    }

    /// <summary>Deleting what a product keeps can't be undone, so it takes a yes from a person or --yes.</summary>
    internal static Removal Settle(Removal removal, bool canAsk, bool yes)
    {
        if (removal is not { Problem: null, Purge: true, There.Kept: { } kept } || yes) return removal;
        var agreed = canAsk && Ask($"Delete {kept.Path}, {Hints.Size(kept.Size)}?");
        return agreed ? removal : removal with { Problem = Problem.NotConfirmed with { Detail = "Deleting what a product keeps can't be undone." } };
    }

    internal static string Describe(Clash clash) => clash switch
    {
        { Product: { } product } => $"{product} already has the command {clash.Command}, and would no longer have it.",
        { Other: { Wins: true } other } => $"{other.File} already has the command {clash.Command}, and still starts when you type it.",
        _ => $"{clash.Other?.File} already has the command {clash.Command}, and no longer starts when you type it.",
    };

    private static bool Ask(Clash clash)
    {
        Session.Say(Describe(clash));
        return Ask("Install anyway?");
    }

    private static bool Ask(string question)
    {
        Console.Error.Write(SafeText.Display(question) + " [y/N] ");
        return Console.ReadLine()?.Trim().ToLowerInvariant() is "y" or "yes";
    }
}
