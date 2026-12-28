using Vapor.Core.Catalog;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Plans;

/// <summary>What the computer allows, the same for every change of a version.</summary>
internal static class PlanFacts
{
    internal static Problem? Refuse(ProductId id, InstallFacts facts)
    {
        if (id.ToString() != "vapor" && facts.Commands.Any(command => command.Name is "vapor" or "vaporsoft")) return Problem.ReservedCommand;
        if (facts.Commands.FirstOrDefault(command => command.InTheWay) is { } blocked) return Problem.CommandInTheWay with { Detail = blocked.Name };
        return !facts.CanMakeCommands && facts.Commands.Count != 0 ? Problem.NoLauncher : null;
    }

    internal static (Dictionary<string, SafePath> Made, string[] Skipped) Shortcuts(IReadOnlyDictionary<string, SafePath> wanted, InstallFacts facts)
    {
        var made = wanted.Where(item => facts.CanMakeShortcuts && !facts.TakenShortcuts.Contains(item.Key))
            .ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal);
        return (made, facts.CanMakeShortcuts ? [.. wanted.Keys.Where(name => !made.ContainsKey(name))] : []);
    }

    /// <summary>A command that the version in use has already was settled when it was installed.</summary>
    internal static Clash[] Clashes(InstallFacts facts, InstalledProduct? installed) => [.. facts.Commands
        .Where(command => installed?.Commands.ContainsKey(command.Name) != true && (command.Product is not null || command.Other is not null))
        .Select(command => new Clash(command.Name, command.Product, command.Other))];
}
