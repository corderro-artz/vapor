using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Versions;
using Vapor.Machine.Installed;
using Vapor.Machine.Kinds;

namespace Vapor.Machine.Tests;

public sealed class SetupTests : SetupCase
{
    [Fact]
    public async Task PutsVaporInPlaceWithItsCommands()
    {
        var report = await Run(Download());
        Assert.Equal("1.0.0", report.Version.ToString());
        Assert.Equal("vapor1.0.0", File.ReadAllText(Path.Combine(VersionFolder("vapor"), Program("vapor"))));
        Assert.Equal(["vapor", "vaporsoft"], Record.Commands.Keys.Order());
        Assert.Equal(Path.Combine(VersionFolder("vapor"), Program("vapor")), Computer.Command("vapor").Program);
        Assert.Empty(Look(Download()));
    }

    [Fact]
    public void ALookChangesNothing()
    {
        var steps = Look(Download());
        Assert.Equal(SetupWork.Place, steps[0].Work);
        Assert.False(Directory.Exists(Folders.Root));
    }

    [Fact]
    public async Task ANewerDownloadKeepsTheOneBefore()
    {
        await Run(Download());
        await Run(Download("2.0.0"));
        Assert.Equal("2.0.0", Record.Current.Version.ToString());
        Assert.Equal("1.0.0", Record.Previous!.Version.Version.ToString());
        Assert.True(Directory.Exists(VersionFolder("vapor")));
    }

    [Fact]
    public async Task RunFromItsPlaceItNeverGoesBack()
    {
        await Run(Download());
        var placed = Path.Combine(VersionFolder("vapor"), Program("vapor"));
        await Run(Download("2.0.0"));
        await Run(new(SemVersion.Parse("1.0.0")!.Value, s_platform, placed, Sha256.Unknown));
        Assert.Equal("2.0.0", Record.Current.Version.ToString());
    }

    [Fact]
    public async Task MakesAMissingCommandAgain()
    {
        var self = Download();
        await Run(self);
        File.Delete(Computer.CommandPath("vaporsoft"));
        Assert.Equal(new SetupStep(SetupWork.Command, "vaporsoft"), Assert.Single(Look(self)));
        await Run(self);
        Assert.Empty(Look(self));
    }

    [Fact]
    public async Task ClearsAwayWhatAStoppedRunLeft()
    {
        var self = Download();
        await Run(self);
        var left = Directory.CreateDirectory(Path.Combine(Folders.Root, "apps", "vaporsoft", "tool", ".new-abc")).FullName;
        Assert.Equal(SetupWork.Clear, Assert.Single(Look(self)).Work);
        await Run(self);
        Assert.False(Directory.Exists(left));
    }
}
