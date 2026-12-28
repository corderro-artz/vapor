using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Cli.Tests;

public sealed class ChangeScreenTests
{
    private static SemVersion V(string text) => SemVersion.Parse(text)!.Value;

    private static InstalledProduct Tool(string version, string? skip = null, string id = "tool") => new("vaporsoft",
        ProductId.Parse(id)!.Value, Kind.App, new(V(version), Sha256.Parse(new string('a', 64))!.Value, "win-x64"), null,
        skip is null ? null : V(skip), new Dictionary<string, SafePath> { [id] = SafePath.Parse("Tool")!.Value },
        new Dictionary<string, SafePath>(), [SafePath.Parse(".tool")!.Value]);

    private static Outcome Of(string id, string before, string? after = null, bool done = true) => new("vaporsoft/" + id)
    {
        Before = Tool(before, id: id),
        Plan = after is null ? null : new SwitchPlan(Tool(after, id: id), [], []),
        There = after is null ? new AlreadyInstalled(Tool(before, id: id), null, null) : null,
        IsDone = done && after is not null,
        Verb = "upgraded",
    };

    [Fact]
    public Task Upgraded() => Verify(Terminal.Render(console => new ChangeScreen(console, console).Upgraded(
    [
        Of("nfty", "2.12.0", "2.13.0") with { IsOpen = true },
        Of("crispr", "0.1.0"),
        Of("old", "1.1.0", "1.0.0") with { Reason = "Loses files" },
        Of("held", "1.0.0") with { There = new AlreadyInstalled(Tool("1.0.0"), null, null) { Skipped = V("1.1.0") } },
        Of("gone", "1.0.0") with { There = null, Note = "no longer in the catalog" },
        Of("busy", "1.0.0", "1.1.0", done: false) with { Problem = Problem.Stopped },
    ])));

    [Fact]
    public Task Planned() => Verify(Terminal.Render(console =>
    {
        var screen = new ChangeScreen(console, console);
        screen.Upgraded([Of("nfty", "2.12.0", "2.13.0", done: false), Of("tool", "1.0.0", "1.1.0", done: false)]);
        screen.Upgraded([Of("crispr", "0.1.0")]);
        screen.Upgraded([]);
    }));

    [Fact]
    public Task RolledBack() => Verify(Terminal.Render(console =>
    {
        var screen = new ChangeScreen(console, console);
        screen.RolledBack(new("vaporsoft/tool") { Before = Tool("1.1.0"), Plan = new SwitchPlan(Tool("1.0.0", "1.1.0"), [], []), IsDone = true, IsOpen = true });
        screen.RolledBack(new("vaporsoft/tool") { Problem = Problem.NoPrevious });
    }));

    [Fact]
    public void WhatWasDoneHasItsWord()
    {
        var upgrade = Of("tool", "1.0.0", "1.1.0");
        Assert.Equal(("upgraded", "1.1.0", "1.0.0"), (upgrade.Action, upgrade.Version?.ToString(), upgrade.Previous?.ToString()));
        Assert.Equal("planned", (upgrade with { IsDone = false }).Action);
        var same = Of("tool", "1.0.0");
        Assert.Equal(("unchanged", "1.0.0", (string?)null), (same.Action, same.Version?.ToString(), same.Previous?.ToString()));
        Assert.Equal("failed", (upgrade with { Problem = Problem.InUse }).Action);
    }

    [Fact]
    public void LeavingAPulledVersionForAnOlderOneNeedsAYes()
    {
        var outcome = Of("tool", "1.1.0", "1.0.0", done: false) with { Question = "tool 1.1.0 was pulled. Go back to 1.0.0?" };
        Assert.Equal(ExitCode.NoAnswer, Question.Settle(outcome, canAsk: false, allowClash: false, yes: false).Problem?.Exit);
        Assert.Null(Question.Settle(outcome, canAsk: false, allowClash: false, yes: true).Problem);
    }
}
