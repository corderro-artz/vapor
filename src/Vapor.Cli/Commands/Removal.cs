using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Commands;

/// <summary>One product on its way off this computer.</summary>
/// <param name="Name">The catalog and the product, or what the person typed until that is known.</param>
internal sealed record Removal(string Name)
{
    internal Kind? Kind { get; init; }

    /// <summary>What there is, or was. Null when that can't be told.</summary>
    internal Removable? There { get; init; }

    /// <summary>What it keeps goes too.</summary>
    internal bool Purge { get; init; }

    internal Problem? Problem { get; init; }

    internal bool IsDone { get; init; }

    internal bool IsNothingToDo => There is { Installed: null } && (!Purge || There.Kept is null);

    internal string Action => Problem is not null ? "failed" : IsNothingToDo ? "unchanged" : IsDone ? "removed" : "planned";
}
