using Vapor.Core.Catalog;
using Vapor.Core.Safety;

namespace Vapor.Core.Plans;

/// <param name="Record">The record of vapor, as it will be written.</param>
/// <param name="Left">The command vapor, when something else keeps it.</param>
public sealed record SetupPlan(InstalledProduct Record, Clash? Left);

/// <summary>What vapor's own record says, which makes it a product like any other.</summary>
public static class SetupRules
{
    private const string Short = "vapor";
    private const string Long = "vaporsoft";

    public static ProductId Vapor { get; } = ProductId.Parse(Short)!.Value;

    /// <param name="self">The vapor that is running.</param>
    /// <param name="facts">What there is to the commands vapor and vaporsoft.</param>
    /// <param name="installed">The record there is, if any.</param>
    /// <param name="allowClash">Take the name vapor also when another program has it.</param>
    public static Answer<SetupPlan> Place(InstalledVersion self, InstallFacts facts, InstalledProduct? installed, bool allowClash)
    {
        if (facts.Commands.Any(command => command.Name == Long && command.InTheWay))
            return Problem.CommandInTheWay with { Detail = Long };
        if (!facts.CanMakeCommands) return Problem.NoLauncher;

        var left = Kept(facts.Commands.FirstOrDefault(command => command.Name == Short), installed, allowClash);
        var program = SafePath.Parse(Short)!.Value;
        var commands = new[] { Short, Long }.Where(name => name != left?.Command)
            .ToDictionary(name => name, _ => program, StringComparer.Ordinal);
        var previous = installed is null || installed.Current.Version == self.Version ? installed?.Previous : installed.AsPrevious();
        return new SetupPlan(new(Source, Vapor, Kind.App, self, previous, null, commands,
            new Dictionary<string, SafePath>(), []), left);
    }

    /// <summary>The catalog that vapor itself is in.</summary>
    public static string Source => Long;

    /// <summary>Why the command vapor stays with whoever has it, if it does.</summary>
    private static Clash? Kept(CommandFacts? command, InstalledProduct? installed, bool allowClash)
    {
        if (command is null) return null;
        var clash = new Clash(command.Name, command.Product, command.Other);
        // A file that vapor didn't make is never replaced.
        if (command.InTheWay) return clash;
        var isTaken = command.Product is not null || command.Other is not null;
        return isTaken && !allowClash && installed?.Commands.ContainsKey(command.Name) != true ? clash : null;
    }
}
