using Vapor.Core.Catalog;
using Vapor.Core.Versions;

namespace Vapor.Core.Plans;

/// <summary>What is wanted for a product that is there already.</summary>
public enum Goal
{
    /// <summary>To have it. Another version is only taken when it is named.</summary>
    Install,

    /// <summary>The newest one, asked for by name. That also takes a version that a rollback left.</summary>
    Upgrade,

    /// <summary>The newest one, as part of everything that is installed.</summary>
    UpgradeAll,
}

/// <summary>What the person asked for, with the product already found in its catalog.</summary>
public sealed record InstallRequest(string Source, Product Product, SemVersion? Exact, bool Prereleases, string Platform)
{
    public Goal Goal { get; init; }
}

/// <summary>What an install comes down to once the version is known.</summary>
public closed record Choice;

public sealed record NewApp(AppRelease Release, Download Download, string Build) : Choice;

/// <param name="Installed">What is there.</param>
/// <param name="Newer">A newer version that this computer could have.</param>
/// <param name="Pulled">Why the installed version was pulled, if it was.</param>
public sealed record AlreadyInstalled(InstalledProduct Installed, SemVersion? Newer, string? Pulled) : Choice
{
    /// <summary>A newer version that an upgrade of everything leaves out, because of a rollback.</summary>
    public SemVersion? Skipped { get; init; }
}

/// <summary>The version that is wanted is the one before, which is still on the disk.</summary>
public sealed record OnDisk : Choice;

/// <param name="File">The other program.</param>
/// <param name="Wins">It comes before vapor's folder on the PATH, so it keeps starting.</param>
public sealed record OtherProgram(string File, bool Wins);

/// <param name="Name">What people type.</param>
/// <param name="Product">Another product of vapor that has this command.</param>
/// <param name="InTheWay">A file that vapor didn't make is where the command has to go.</param>
/// <param name="Other">A program with this name elsewhere on the PATH.</param>
public sealed record CommandFacts(string Name, string? Product, bool InTheWay, OtherProgram? Other);

/// <param name="Commands">One for each command of the version.</param>
/// <param name="TakenShortcuts">Shortcuts with these names belong to something else.</param>
/// <param name="FreeBytes">What the disk has left, or null if nobody can tell.</param>
/// <param name="CanMakeCommands">On Windows the launcher has to be there.</param>
/// <param name="CanMakeShortcuts">macOS has none in format 1.</param>
public sealed record InstallFacts(IReadOnlyList<CommandFacts> Commands, IReadOnlyCollection<string> TakenShortcuts,
    long? FreeBytes, bool CanMakeCommands, bool CanMakeShortcuts);

/// <summary>A command that something else has too. The person decides.</summary>
public sealed record Clash(string Command, string? Product, OtherProgram? Other);

/// <summary>Something to carry out, which ends with a new record.</summary>
/// <param name="Record">What is written down once everything else is in place.</param>
/// <param name="Clashes">Each needs a yes before anything is changed.</param>
/// <param name="SkippedShortcuts">Not made, because something else has the name.</param>
public closed record Change(InstalledProduct Record, IReadOnlyList<Clash> Clashes, IReadOnlyList<string> SkippedShortcuts);

/// <param name="Record">What is written down.</param>
/// <param name="Release">The version.</param>
/// <param name="Download">The file.</param>
/// <param name="Substitute">It is the x64 build on Windows on Arm.</param>
/// <param name="Clashes">Each needs a yes.</param>
/// <param name="SkippedShortcuts">Not made.</param>
public sealed record InstallPlan(InstalledProduct Record, AppRelease Release, Download Download, bool Substitute,
    IReadOnlyList<Clash> Clashes, IReadOnlyList<string> SkippedShortcuts) : Change(Record, Clashes, SkippedShortcuts);

/// <summary>Goes to the version before, which is still on the disk. Only the record, commands and shortcuts change.</summary>
public sealed record SwitchPlan(InstalledProduct Record, IReadOnlyList<Clash> Clashes, IReadOnlyList<string> SkippedShortcuts)
    : Change(Record, Clashes, SkippedShortcuts);

/// <summary>What there is to do for one product: carry out a plan, or nothing.</summary>
public union Outlook(InstallPlan, SwitchPlan, AlreadyInstalled);
