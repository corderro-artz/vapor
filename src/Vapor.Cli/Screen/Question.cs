using Vapor.Cli.Commands;
using Vapor.Core;
using Vapor.Core.Plans;

namespace Vapor.Cli.Screen;

internal static class Question
{
    /// <summary>Only a person or --allow-clash may say yes, because a catalog could name its command git.</summary>
    internal static Outcome Settle(Outcome outcome, bool canAsk)
    {
        var refused = outcome.Plan?.Clashes.FirstOrDefault(clash => !canAsk || !Ask(clash));
        return refused is null ? outcome : outcome with { Problem = Problem.CommandTaken with { Detail = Describe(refused) } };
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
        Console.Error.Write("Install anyway? [y/N] ");
        return Console.ReadLine()?.Trim().ToLowerInvariant() is "y" or "yes";
    }
}
