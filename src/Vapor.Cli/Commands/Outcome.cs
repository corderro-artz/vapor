using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Versions;

namespace Vapor.Cli.Commands;

/// <summary>One product on its way through an install.</summary>
/// <param name="Name">What the person typed, until the product is known.</param>
internal sealed record Outcome(string Name)
{
    /// <summary>Null when there is no such product.</summary>
    internal InstallRequest? Request { get; init; }

    /// <summary>What to do, or what was done.</summary>
    internal InstallPlan? Plan { get; init; }

    internal AlreadyInstalled? There { get; init; }

    internal Problem? Problem { get; init; }

    internal bool IsDone { get; init; }

    internal Kind? Kind => Request?.Product.Kind;

    internal SemVersion? Version => Problem is null ? Plan?.Record.Current.Version ?? There?.Installed.Current.Version : null;

    internal string Action => Problem is not null ? "failed" : There is not null ? "unchanged" : IsDone ? "installed" : "planned";

    /// <summary>With several products it is the code of the first failure.</summary>
    internal static int Exit(IEnumerable<Outcome> outcomes, Problem? error) =>
        (int)((error ?? outcomes.Select(outcome => outcome.Problem).FirstOrDefault(problem => problem is not null))?.Exit ?? ExitCode.Done);
}
