using Vapor.Core;
using Vapor.Core.Plans;

namespace Vapor.Machine.Tests;

public sealed class RollbackTests : ChangeCase
{
    [Fact]
    public async Task GoesBackWithoutADownload()
    {
        var (_, two) = await Installed();
        await Upgrade(two);
        await RollBack(two);
        Is("1.0.0", before: "2.0.0");
        Assert.Equal("2.0.0", Record.Skip?.ToString());
        Assert.Equal("mine", await File.ReadAllTextAsync(Settings, Stop));

        Assert.True(Outlook(two.Request with { Goal = Goal.UpgradeAll }) is AlreadyInstalled { Skipped: not null });
        Assert.True(Outlook(two.Request with { Goal = Goal.Upgrade }) is SwitchPlan);
        await Upgrade(two);
        Is("2.0.0", before: "1.0.0");
        Assert.Null(Record.Skip);
    }

    [Theory]
    [InlineData("lock", "2.0.0", "1.0.0")]
    [InlineData("record", "1.0.0", "2.0.0")]
    [InlineData("commands", "1.0.0", "2.0.0")]
    [InlineData("shortcuts", "1.0.0", "2.0.0")]
    public async Task ARollbackThatStopsEndsInOneOfTheTwo(string step, string version, string before)
    {
        var (_, two) = await Installed();
        await Upgrade(two);
        await Assert.ThrowsAsync<PowerCut>(() => RollBack(two, Cut(step)));
        await Mend(two);
        Is(version, before);
    }

    [Fact]
    public async Task ThereHasToBeSomethingToGoBackTo()
    {
        var offer = Make();
        Assert.True(Computer.Planner.LookBack("vaporsoft", offer.Request.Product.Id) is Problem none && none == Problem.NotInstalled);
        await Install(offer);
        Assert.True(Computer.Planner.LookBack("vaporsoft", offer.Request.Product.Id) is Problem first && first == Problem.NoPrevious);
    }

    [Fact]
    public async Task AVersionThatIsGoneFromTheDiskIsNotGoneBackTo()
    {
        var (_, two) = await Installed();
        await Upgrade(two);
        Directory.Delete(VersionFolder(), recursive: true);
        Assert.True(Computer.Planner.LookBack("vaporsoft", two.Request.Product.Id) is Problem problem && problem == Problem.NoPrevious);
    }

    [Fact]
    public async Task ACommandThatAVersionNoLongerHasGoesAndComesBack()
    {
        var one = Version("1.0.0");
        var two = Version("2.0.0", command: "tool2").After(one);
        await Install(one);
        await Upgrade(two);
        Assert.False(Computer.Command("tool").Exists);
        Assert.True(Computer.Command("tool2").Exists);

        await RollBack(two);
        Assert.True(Computer.Command("tool").Exists);
        Assert.False(Computer.Command("tool2").Exists);
    }

    [Fact]
    public async Task ARollbackNeverTakesACommandFromAnotherProduct()
    {
        var one = Version("1.0.0");
        var two = Version("2.0.0", command: "tool2").After(one);
        await Install(one);
        await Upgrade(two);
        await Install(Make("other"));

        Assert.True(Computer.Planner.LookBack("vaporsoft", two.Request.Product.Id) is Problem problem && problem.Code == "command-taken");
        Assert.Contains("other", Path.GetRelativePath(Folders.Root, Computer.Command("tool").Program!), StringComparison.Ordinal);
    }
}
