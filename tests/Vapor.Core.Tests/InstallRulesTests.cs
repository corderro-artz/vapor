using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Tests;

public sealed class InstallRulesTests
{
    private const string Windows = "win-x64";

    private static SemVersion V(string text) => SemVersion.Parse(text)!.Value;

    private static Sha256 Hash(char digit) => Sha256.Parse(new string(digit, 64))!.Value;

    private static AppRelease App(string version, char hash = 'a', params string[] platforms) => new(V(version),
        (platforms.Length == 0 ? [Windows, "linux-x64"] : platforms).ToDictionary(p => p, _ => new Download("https://example.com/a.zip", Hash(hash), 1000, null)),
        new Dictionary<string, SafePath> { ["tool"] = SafePath.Parse("cli/Tool")!.Value },
        new Dictionary<string, SafePath> { ["Tool"] = SafePath.Parse("Tool.Desktop")!.Value }, [SafePath.Parse(".tool")!.Value]);

    private static Product Tool(params Release[] versions) => Tool(Kind.App, [], versions);

    private static Product Tool(Kind kind, Dictionary<SemVersion, string> pulled, params Release[] versions) =>
        new(ProductId.Parse("tool")!.Value, kind, "Tool", "A tool", "Someone", "MIT", null, null, null, null, pulled, versions);

    private static InstallRequest Ask(Product product, string? exact = null, bool pre = false, string platform = Windows) =>
        new("vaporsoft", product, exact is null ? null : V(exact), pre, platform);

    private static InstalledProduct Have(string version, char hash = 'a') => new("vaporsoft", ProductId.Parse("tool")!.Value, Kind.App,
        new(V(version), Hash(hash), Windows), null, null, new Dictionary<string, SafePath>(), new Dictionary<string, SafePath>(), []);

    private static string Chosen(InstallRequest request, InstalledProduct? installed = null) => InstallRules.Choose(request, installed) switch
    {
        Choice choice => choice switch
        {
            NewApp app => $"new {app.Release.Version} {app.Build}",
            OnDisk => "on disk",
            AlreadyInstalled there => $"there {there.Installed.Current.Version} newer:{there.Newer} pulled:{there.Pulled}",
        },
        Problem problem => problem.Code,
    };

    [Theory]
    [InlineData(null, false, Windows, "new 1.1.0 win-x64")]
    [InlineData(null, true, Windows, "new 2.0.0-beta win-x64")]
    [InlineData("1.0.0", false, Windows, "new 1.0.0 win-x64")]
    [InlineData("2.0.0-beta", false, Windows, "new 2.0.0-beta win-x64")]
    [InlineData("1.2.0", false, Windows, "pulled")]
    [InlineData("9.0.0", false, Windows, "no-such-version")]
    [InlineData(null, false, "win-arm64", "new 1.1.0 win-x64")]
    [InlineData(null, false, "osx-arm64", "no-download")]
    [InlineData("1.0.0", false, "osx-arm64", "no-download")]
    public void ChoosesTheVersion(string? exact, bool pre, string platform, string expected)
    {
        var product = Tool(Kind.App, new() { [V("1.2.0")] = "Loses files" }, App("2.0.0-beta"), App("1.2.0"), App("1.1.0"), App("1.0.0"));
        Assert.Equal(expected, Chosen(Ask(product, exact, pre, platform)));
    }

    [Theory]
    [InlineData(Kind.Library, "is-library")]
    [InlineData(Kind.Theme, "kind-not-supported")]
    [InlineData(Kind.Web, "kind-not-supported")]
    public void OnlyInstallsApps(Kind kind, string expected) => Assert.Equal(expected, Chosen(Ask(Tool(kind, []))));

    [Theory]
    [InlineData("1.1.0", null, "there 1.1.0 newer: pulled:")]
    [InlineData("1.1.0", "1.1.0", "there 1.1.0 newer: pulled:")]
    [InlineData("1.0.0", null, "there 1.0.0 newer:1.1.0 pulled:")]
    [InlineData("1.2.0", null, "there 1.2.0 newer: pulled:Loses files")]
    [InlineData("1.0.0", "1.1.0", "new 1.1.0 win-x64")]
    public void LeavesWhatIsInstalled(string installed, string? exact, string expected)
    {
        var product = Tool(Kind.App, new() { [V("1.2.0")] = "Loses files" }, App("1.2.0"), App("1.1.0"), App("1.0.0"));
        Assert.Equal(expected, Chosen(Ask(product, exact), Have(installed)));
    }

    [Fact]
    public void WarnsWhenAPublishedVersionChanged() => Assert.Equal("hash-changed", Chosen(Ask(Tool(App("1.0.0", 'b'))), Have("1.0.0", 'a')));

    private static Answer<InstallPlan> Plan(CommandFacts command, string[]? shortcuts = null, long? free = 4000, bool launcher = true,
        string platform = Windows, bool canMakeShortcuts = true)
    {
        var request = Ask(Tool(App("1.0.0")), platform: platform);
        var app = InstallRules.Choose(request, null) is Choice and NewApp chosen ? chosen : throw new InvalidOperationException();
        return InstallRules.Plan(request, app, new([command], shortcuts ?? [], free, launcher, canMakeShortcuts));
    }

    private static readonly CommandFacts s_free = new("tool", null, false, null);

    [Fact]
    public void PlansTheRecord()
    {
        var plan = Plan(s_free) is InstallPlan made ? made : throw new InvalidOperationException();
        Assert.Equal("vaporsoft/tool", plan.Record.FullName);
        Assert.Equal(new(V("1.0.0"), Hash('a'), Windows), plan.Record.Current);
        Assert.Equal(["tool"], plan.Record.Commands.Keys);
        Assert.Equal(["Tool"], plan.Record.Shortcuts.Keys);
        Assert.Empty(plan.Clashes);
        Assert.False(plan.Substitute);
    }

    [Fact]
    public void SaysWhenItTakesTheBuildForAnotherProcessor() =>
        Assert.True(Plan(s_free, platform: "win-arm64") is InstallPlan { Substitute: true } plan && plan.Record.Current.Platform == Windows);

    [Fact]
    public void LeavesOutAShortcutThatIsTaken()
    {
        var plan = Plan(s_free, ["Tool"]) is InstallPlan made ? made : throw new InvalidOperationException();
        Assert.Empty(plan.Record.Shortcuts);
        Assert.Equal(["Tool"], plan.SkippedShortcuts);
    }

    [Fact]
    public void MakesNoShortcutWhereThereAreNone() =>
        Assert.True(Plan(s_free, canMakeShortcuts: false) is InstallPlan { SkippedShortcuts.Count: 0, Record.Shortcuts.Count: 0 });

    [Fact]
    public void AShortcutKeepsItsIdInEveryVersion()
    {
        Assert.Equal("vapor.vaporsoft.tool.2e53bdcd", Have("1.0.0").ShortcutId("Tool"));
        Assert.Equal(Have("1.0.0").ShortcutId("Tool"), Have("2.0.0").ShortcutId("Tool"));
        Assert.NotEqual(Have("1.0.0").ShortcutId("Tool"), Have("1.0.0").ShortcutId("Tool 2"));
    }

    [Fact]
    public void AsksWhenSomethingElseHasTheCommand()
    {
        var elsewhere = new OtherProgram("C:/bin/tool.exe", true);
        Assert.True(Plan(s_free with { Other = elsewhere }) is InstallPlan one && one.Clashes.Single() == new Clash("tool", null, elsewhere));
        Assert.True(Plan(s_free with { Product = "vaporsoft/other" }) is InstallPlan two && two.Clashes.Single().Product == "vaporsoft/other");
    }

    [Fact]
    public void RefusesWhatCannotWork()
    {
        static string? Code(Answer<InstallPlan> answer) => answer is Problem problem ? problem.Code : null;
        Assert.Equal("command-in-the-way", Code(Plan(s_free with { InTheWay = true })));
        Assert.Equal("reserved-command", Code(Plan(s_free with { Name = "vapor" })));
        Assert.Equal("reserved-command", Code(Plan(s_free with { Name = "vaporsoft" })));
        Assert.Equal("no-launcher", Code(Plan(s_free, launcher: false)));
        Assert.Equal("no-space", Code(Plan(s_free, free: 3999)));
        Assert.Null(Code(Plan(s_free, free: null)));
    }
}
