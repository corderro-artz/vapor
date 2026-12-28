using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Versions;

namespace Vapor.Cli.Commands;

/// <summary>One product on its way through an install, an upgrade or a rollback.</summary>
/// <param name="Name">What the person typed, until the product is known.</param>
internal sealed record Outcome(string Name)
{
    /// <summary>Null when there is no such product, and for a rollback, which needs no catalog.</summary>
    internal InstallRequest? Request { get; init; }

    /// <summary>What was in use before, if anything was.</summary>
    internal InstalledProduct? Before { get; init; }

    /// <summary>What to do, or what was done.</summary>
    internal Change? Plan { get; init; }

    /// <summary>Makes the plan once more, under the lock.</summary>
    internal Func<Answer<Outlook>>? Again { get; init; }

    internal AlreadyInstalled? There { get; init; }

    /// <summary>Why the version in use was pulled, if it was.</summary>
    internal string? Reason { get; init; }

    /// <summary>Why nothing is done.</summary>
    internal string? Note { get; init; }

    /// <summary>What to ask before going ahead. --yes answers it.</summary>
    internal string? Question { get; init; }

    internal Problem? Problem { get; init; }

    internal bool IsDone { get; init; }

    /// <summary>A program of the version before is open, and stays on it until it is started again.</summary>
    internal bool IsOpen { get; init; }

    /// <summary>What it is called when it is done.</summary>
    internal string Verb { get; init; } = "installed";

    internal Kind? Kind => Request?.Product.Kind ?? Before?.Kind ?? There?.Installed.Kind;

    internal SemVersion? Version => Problem is null
        ? Plan?.Record.Current.Version ?? There?.Installed.Current.Version ?? Before?.Current.Version : null;

    /// <summary>The version that gave way, or would.</summary>
    internal SemVersion? Previous => Problem is null && Plan is not null ? Before?.Current.Version : null;

    internal string Action => Problem is not null ? "failed" : Plan is null ? "unchanged" : IsDone ? Verb : "planned";

    /// <summary>With several products it is the code of the first failure.</summary>
    internal static int Exit(IEnumerable<Problem?> problems, Problem? error) =>
        (int)((error ?? problems.FirstOrDefault(problem => problem is not null))?.Exit ?? ExitCode.Done);
}
