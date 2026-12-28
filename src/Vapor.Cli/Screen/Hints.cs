using Vapor.Core.Plans;
using Vapor.Machine;

namespace Vapor.Cli.Screen;

internal static class Hints
{
    internal static string HowToStart(InstalledProduct product, Computer computer)
    {
        var commands = product.Commands.Keys.Select(name => computer.FindsCommands ? name : computer.CommandPath(name)).ToArray();
        var menu = OperatingSystem.IsWindows() ? "the Start menu" : "the applications menu";
        var shortcuts = product.Shortcuts.Count == 0 ? "" : $"open {string.Join(" or ", product.Shortcuts.Keys)} from {menu}";
        if (commands.Length == 0) return shortcuts.Length == 0 ? "" : char.ToUpperInvariant(shortcuts[0]) + shortcuts[1..] + ".";
        return $"Type {string.Join(" or ", commands)} in a terminal{(shortcuts.Length == 0 ? "" : ", or " + shortcuts)}.";
    }

    internal static string Size(long bytes) => bytes switch
    {
        < 1_000 => FormattableString.Invariant($"{bytes} bytes"),
        < 1_000_000 => FormattableString.Invariant($"{bytes / 1_000} KB"),
        _ => FormattableString.Invariant($"{bytes / 1_000_000} MB"),
    };

    /// <summary>A platform such as win-x64, as people say it.</summary>
    internal static string System(string platform) => platform
        .Replace("win-", "Windows ", StringComparison.Ordinal)
        .Replace("osx-", "macOS ", StringComparison.Ordinal)
        .Replace("linux-", "Linux ", StringComparison.Ordinal);
}
