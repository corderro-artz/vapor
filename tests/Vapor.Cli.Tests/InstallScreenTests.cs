using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Plans;

namespace Vapor.Cli.Tests;

public sealed class InstallScreenTests
{
    [Fact]
    public Task Failures()
    {
        var product = Sample.Read().Products.Single(product => product.Id.ToString() == "tool") with { Repo = "https://github.com/example/tool" };
        var outcome = new Outcome("vaporsoft/tool") { Request = new("vaporsoft", product, null, false, "win-x64") };
        return Verify(Terminal.Render(console =>
        {
            var screen = new FailureScreen(console);
            screen.Write(outcome, Problem.NoDownload);
            screen.Write(outcome with { Plan = Sample.PlanFor(outcome.Request!) }, Problem.HashMismatch with { Detail = "expected  b39b\nreceived  71c0" });
            screen.Write(outcome, Problem.IsLibrary with { Detail = "vapor add tool" });
            screen.Write(outcome, Problem.Unfinished with { Detail = "The disk said no." });
        }));
    }

    [Fact]
    public void SaysWhichProgramWins()
    {
        Assert.Contains("still starts", Question.Describe(new("git", null, new("C:/git.exe", true))), StringComparison.Ordinal);
        Assert.Contains("no longer starts", Question.Describe(new("git", null, new("C:/git.exe", false))), StringComparison.Ordinal);
        Assert.Contains("vaporsoft/other", Question.Describe(new("git", "vaporsoft/other", null)), StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutAPersonATakenCommandStopsIt()
    {
        var request = new InstallRequest("vaporsoft", Sample.Read().Products.Single(product => product.Id.ToString() == "tool"), null, false, "win-x64");
        var plan = Sample.PlanFor(request) with { Clashes = [new("tool", null, new("C:/tool.exe", true))] };
        Assert.Equal(ExitCode.NoAnswer, Question.Settle(new("tool") { Request = request, Plan = plan }, canAsk: false, allowClash: false, yes: false).Problem?.Exit);
    }

    [Theory]
    [InlineData("win-x64", "Windows x64")]
    [InlineData("osx-arm64", "macOS arm64")]
    [InlineData("linux-x64", "Linux x64")]
    public void NamesTheSystem(string platform, string expected) => Assert.Equal(expected, Hints.System(platform));

    /// <summary>A path that is cut in two can't be copied or searched for. A terminal wraps by itself.</summary>
    [Fact]
    public void NeverBreaksALongPath()
    {
        var path = "C:/Users/somebody/" + new string('a', 100) + "/tool.exe";
        var text = Terminal.Render(console => new Lines(console).Line($"  {path} already has the command tool."), width: 80);
        Assert.Contains(path + " already has the command tool.", text, StringComparison.Ordinal);
    }
}
