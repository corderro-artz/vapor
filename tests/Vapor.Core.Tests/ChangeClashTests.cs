using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Tests;

public sealed class ChangeClashTests
{
    private static readonly string[] s_versions = ["1.2.0", "1.0.0"];

    private static Dictionary<string, SafePath> Paths() => new() { ["tool"] = SafePath.Parse("cli/Tool")!.Value };

    private static SemVersion V(string text) => SemVersion.Parse(text)!.Value;

    private static Sha256 Hash => Sha256.Parse(new string('a', 64))!.Value;

    private static Product Tool() => new(ProductId.Parse("tool")!.Value, Kind.App, "Tool", "A tool", "Someone", "MIT", null, null, null, null,
        new Dictionary<SemVersion, string>(), [.. s_versions.Select(version => new AppRelease(V(version),
            new Dictionary<string, Download> { ["win-x64"] = new("https://example.com/a.zip", Hash, 1000, null) }, Paths(), Paths(), []))]);

    [Fact]
    public void OnlyANewCommandCanClash()
    {
        var installed = new InstalledProduct("vaporsoft", ProductId.Parse("tool")!.Value, Kind.App,
            new(V("1.0.0"), Hash, "win-x64"), null, null, Paths(), Paths(), []);
        var request = new InstallRequest("vaporsoft", Tool(), null, false, "win-x64") { Goal = Goal.Upgrade };
        var app = InstallRules.Choose(request, installed) is Choice and NewApp chosen ? chosen : throw new InvalidOperationException();
        var facts = new InstallFacts([new("tool", null, false, new OtherProgram("C:/bin/tool.exe", true))], [], null, true, true);
        var plan = InstallRules.Plan(request, app, facts, installed) is InstallPlan made ? made : throw new InvalidOperationException();
        Assert.Empty(plan.Clashes);
        Assert.Equal(V("1.0.0"), plan.Record.Previous!.Version.Version);
        Assert.Equal(["tool"], plan.Record.Previous.Commands.Keys);
    }
}
