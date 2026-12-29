using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Tests;

public sealed class SetupRulesTests
{
    private static InstalledVersion Version(string version, Sha256? hash = null) =>
        new(SemVersion.Parse(version)!.Value, hash ?? Sha256.Unknown, "linux-x64");

    private static InstallFacts Facts(OtherProgram? other = null, string? product = null, bool vaporInTheWay = false,
        bool vaporsoftInTheWay = false, bool canMakeCommands = true) => new(
        [new("vapor", product, vaporInTheWay, other), new("vaporsoft", null, vaporsoftInTheWay, null)], [], null, canMakeCommands, true);

    private static SetupPlan Plan(InstallFacts facts, InstalledProduct? installed = null, bool allowClash = false, string version = "0.4.0") =>
        SetupRules.Place(Version(version), facts, installed, allowClash) is SetupPlan plan ? plan : throw new InvalidOperationException("No plan.");

    private static Problem Refused(InstallFacts facts) =>
        SetupRules.Place(Version("0.4.0"), facts, null, false) is Problem problem ? problem : throw new InvalidOperationException("No problem.");

    [Fact]
    public void GivesVaporBothItsCommands()
    {
        var plan = Plan(Facts());
        Assert.Equal("vaporsoft/vapor", plan.Record.FullName);
        Assert.Equal(["vapor", "vaporsoft"], plan.Record.Commands.Keys.Order());
        Assert.All(plan.Record.Commands.Values, path => Assert.Equal("vapor", path.ToString()));
        Assert.Null(plan.Record.Previous);
        Assert.Null(plan.Left);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void LeavesTheNameVaporToAnotherProgram(bool program, bool product, bool file)
    {
        var plan = Plan(Facts(program ? new("/usr/bin/vapor", true) : null, product ? "other/tool" : null, file));
        Assert.Equal(["vaporsoft"], plan.Record.Commands.Keys);
        Assert.Equal("vapor", plan.Left!.Command);
    }

    [Fact]
    public void TakesTheNameWhenItIsAllowedTo()
    {
        var plan = Plan(Facts(new("/usr/bin/vapor", true)), allowClash: true);
        Assert.Equal(["vapor", "vaporsoft"], plan.Record.Commands.Keys.Order());
        Assert.Null(plan.Left);
    }

    [Fact]
    public void NeverReplacesAFileThatIsNotItsOwn() => Assert.Equal(["vaporsoft"], Plan(Facts(vaporInTheWay: true), allowClash: true).Record.Commands.Keys);

    [Fact]
    public void KeepsTheNameItAlreadyHas()
    {
        var installed = Plan(Facts(), version: "0.3.0").Record;
        var plan = Plan(Facts(new("/usr/bin/vapor", true)), installed);
        Assert.Equal(["vapor", "vaporsoft"], plan.Record.Commands.Keys.Order());
        Assert.Equal("0.3.0", plan.Record.Previous!.Version.Version.ToString());
    }

    [Fact]
    public void RefusesWithoutAPlaceForVaporsoftOrALauncher()
    {
        Assert.Equal(Problem.CommandInTheWay.Code, Refused(Facts(vaporsoftInTheWay: true)).Code);
        Assert.Equal(Problem.NoLauncher, Refused(Facts(canMakeCommands: false)));
    }

    [Fact]
    public void AnUnknownHashIsNotAChangedOne()
    {
        var release = new AppRelease(SemVersion.Parse("0.4.0")!.Value,
            new Dictionary<string, Download> { ["linux-x64"] = new("https://example.com/a", Sha256.Parse(new string('a', 64))!.Value, 1, null) },
            new Dictionary<string, SafePath>(), new Dictionary<string, SafePath>(), []);
        var product = new Product(SetupRules.Vapor, Kind.App, "vapor", "vapor", "Vaporsoft", "MIT", null, null, null, null,
            new Dictionary<SemVersion, string>(), [release]);
        Assert.False(InstallRules.HashChanged(product, Version("0.4.0")));
        Assert.True(InstallRules.HashChanged(product, Version("0.4.0", Sha256.Parse(new string('b', 64))!.Value)));
    }
}
