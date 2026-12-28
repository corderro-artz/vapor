using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Tests;

public sealed class SwitchRulesTests
{
    private static SemVersion V(string text) => SemVersion.Parse(text)!.Value;

    private static Dictionary<string, SafePath> Paths(params string[] names) => names.ToDictionary(name => name, _ => SafePath.Parse("cli/Tool")!.Value);

    private static InstalledVersion Build(string version) => new(V(version), Sha256.Parse(new string('a', 64))!.Value, "win-x64");

    private static InstalledProduct Have(string current, string? previous = null, string? skip = null) => new("vaporsoft",
        ProductId.Parse("tool")!.Value, Kind.App, Build(current),
        previous is null ? null : new(Build(previous), Paths("tool"), Paths("Tool"), []),
        skip is null ? null : V(skip), Paths("tool"), Paths("Tool"), []);

    private static InstallFacts Facts(params CommandFacts[] commands) => new(commands, [], null, true, true);

    private static readonly CommandFacts s_tool = new("tool", null, false, null);

    [Fact]
    public void ARollbackSwapsTheTwoVersionsAndSkipsTheOneLeft()
    {
        var plan = SwitchRules.RollBack(Have("1.2.0", "1.1.0"), Facts(s_tool)) is SwitchPlan made ? made : throw new InvalidOperationException();
        Assert.Equal((V("1.1.0"), V("1.2.0"), V("1.2.0")),
            (plan.Record.Current.Version, plan.Record.Previous!.Version.Version, plan.Record.Skip!.Value));
    }

    [Fact]
    public void GoingForwardAgainSkipsNothing()
    {
        var plan = SwitchRules.RollBack(Have("1.1.0", "1.2.0", "1.2.0"), Facts(s_tool)) is SwitchPlan made ? made : throw new InvalidOperationException();
        Assert.Null(plan.Record.Skip);
    }

    [Fact]
    public void ARollbackNeedsAVersionBeforeAndItsCommands()
    {
        static string? Code(Answer<SwitchPlan> answer) => answer is Problem problem ? problem.Code : null;
        Assert.Equal("no-previous", Code(SwitchRules.RollBack(Have("1.0.0"), Facts(s_tool))));
        Assert.Equal("command-taken", Code(SwitchRules.RollBack(Have("1.2.0", "1.1.0") with { Commands = Paths() },
            Facts(s_tool with { Product = "vaporsoft/other" }))));
    }
}
