using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Tests;

public sealed class RemoveScreenTests
{
    private static readonly InstalledProduct s_tool = new("vaporsoft", ProductId.Parse("tool")!.Value, Kind.App,
        new(SemVersion.Parse("1.0.0")!.Value, Sha256.Parse(new string('a', 64))!.Value, "win-x64"), null, null,
        new Dictionary<string, SafePath> { ["tool"] = SafePath.Parse("Tool")!.Value },
        new Dictionary<string, SafePath> { ["The tool"] = SafePath.Parse("Tool")!.Value }, []);

    private static readonly KeptFolder s_kept = new("C:/vapor/keep/vaporsoft/tool", 4_200);

    private static Removal Of(InstalledProduct? installed, KeptFolder? kept, bool purge = false, bool done = true) =>
        new("vaporsoft/tool") { There = new(installed, kept), Purge = purge, IsDone = done };

    [Fact]
    public Task Removed() => Verify(Terminal.Render(console =>
    {
        var screen = new RemoveScreen(console, console);
        screen.Write(Of(s_tool, s_kept));
        screen.Write(Of(s_tool, s_kept, purge: true));
        screen.Write(Of(s_tool, null));
        screen.Write(Of(null, null));
        screen.Write(Of(null, s_kept));
        screen.Write(Of(null, s_kept, purge: true));
    }));

    [Fact]
    public Task Planned() => Verify(Terminal.Render(console =>
    {
        var screen = new RemoveScreen(console, console);
        screen.Write(Of(s_tool, s_kept, done: false));
        screen.Write(Of(s_tool, s_kept, purge: true, done: false));
    }));

    [Fact]
    public Task Failures() => Verify(Terminal.Render(console =>
    {
        var screen = new RemoveScreen(console, console);
        screen.Write(new Removal("vaporsoft/tool") { Problem = Problem.InUse });
        screen.Write(new Removal("vaporsoft/tool") { Problem = Problem.PurgeFailed with { Detail = "The disk said no." } });
    }));

    [Theory]
    [InlineData(true, false, false, "planned")]
    [InlineData(true, false, true, "removed")]
    [InlineData(false, false, true, "unchanged")]
    [InlineData(false, true, true, "removed")]
    public void SaysWhatWasDone(bool installed, bool purge, bool done, string action) =>
        Assert.Equal(action, Of(installed ? s_tool : null, s_kept, purge, done).Action);

    [Fact]
    public void DeletingWhatIsKeptNeedsAYes()
    {
        var removal = Of(s_tool, s_kept, purge: true, done: false);
        Assert.Equal(ExitCode.NoAnswer, Question.Settle(removal, canAsk: false, yes: false).Problem?.Exit);
        Assert.Null(Question.Settle(removal, canAsk: false, yes: true).Problem);
        // Without --purge there is nothing to ask.
        Assert.Null(Question.Settle(removal with { Purge = false }, canAsk: false, yes: false).Problem);
    }

    [Theory]
    [InlineData("tool", "vaporsoft/tool")]
    [InlineData("vaporsoft/tool", "vaporsoft/tool")]
    [InlineData("other/tool", "other/tool")]
    [InlineData("alone", "other/alone")]
    [InlineData("absent", null)]
    [InlineData("vaporsoft/alone", null)]
    public void FindsWhatIsHere(string name, string? expected) =>
        Assert.Equal(expected, Names.Match(name, ["other/alone", "other/tool", "vaporsoft/tool"]));
}
