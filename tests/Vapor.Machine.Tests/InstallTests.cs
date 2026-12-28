using Vapor.Core;
using Vapor.Core.Plans;

namespace Vapor.Machine.Tests;

public sealed class InstallTests : InstallCase
{
    [Fact]
    public async Task PutsEverythingInPlace()
    {
        await Install(Make());
        IsInstalled();
        // What the app writes beside itself lands in the kept folder.
        File.WriteAllText(Path.Combine(VersionFolder(), ".tool", "settings"), "mine");
        Assert.Equal("mine", File.ReadAllText(Path.Combine(Kept, "settings")));
        Assert.Single(Directory.GetFiles(Folders.Logs));
    }

    [Fact]
    public async Task TheSameAgainHasNothingToDo()
    {
        var offer = Make();
        await Install(offer);
        Assert.True(Look(offer.Request) is Outlook outlook && outlook is AlreadyInstalled { Newer: null, Pulled: null });
    }

    [Theory]
    [InlineData("lock")]
    [InlineData("download")]
    [InlineData("unpack")]
    [InlineData("link")]
    [InlineData("rename")]
    public async Task StoppedBeforeTheRecordItWasNeverInstalled(string step)
    {
        var offer = Make();
        await Assert.ThrowsAsync<PowerCut>(() => Install(offer, reached => { if (reached == step) throw new PowerCut(); }));
        Assert.Empty(Computer.Records.All());
        Assert.False(Computer.Command("tool").Exists);
        await Install(offer);
        IsInstalled();
    }

    [Fact]
    public async Task StoppedAfterTheRecordTheNextRunFinishesIt()
    {
        var offer = Make();
        await Assert.ThrowsAsync<PowerCut>(() => Install(offer, reached => { if (reached == "record") throw new PowerCut(); }));
        Assert.False(Computer.Command("tool").Exists);
        await Installer(offer).MendAsync(Assert.Single(Computer.Records.All()).Product!, Stop);
        IsInstalled();
    }

    [Fact]
    public async Task WhatIsLeftOfAStoppedInstallNeverTakesTheKeptFolderWithIt()
    {
        var offer = Make();
        await Assert.ThrowsAsync<PowerCut>(() => Install(offer, reached =>
        {
            if (reached != "rename") return;
            File.WriteAllText(Path.Combine(VersionFolder(), ".tool", "settings"), "mine");
            throw new PowerCut();
        }));
        await Install(offer);
        Assert.Equal("mine", File.ReadAllText(Path.Combine(VersionFolder(), ".tool", "settings")));
    }

    [Theory]
    [InlineData("../evil", "bad-archive")]
    [InlineData(".tool/settings", "kept-folder-inside")]
    public async Task ABadArchiveChangesNothing(string name, string code)
    {
        var problem = await Assert.ThrowsAsync<ProblemException>(() => Install(Make("tool", new Entry(name))));
        Assert.Equal(code, problem.Problem.Code);
        IsUntouched();
    }

    [Fact]
    public async Task CtrlCBeforeTheRecordChangesNothing()
    {
        using var stop = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Install(Make(), reached => { if (reached == "link") stop.Cancel(); }, stop: stop.Token));
        IsUntouched();
    }

    private void IsUntouched()
    {
        Assert.Empty(Computer.Records.All());
        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(VersionFolder())!));
        Assert.False(Computer.Command("tool").Exists);
    }

    [Fact]
    public async Task ADamagedRecordIsMendedAndTheSettingsStay()
    {
        var offer = Make();
        await Install(offer);
        File.WriteAllText(Path.Combine(Kept, "settings"), "mine");
        File.WriteAllText(Path.Combine(Folders.Root, "state", "vaporsoft", "tool.json"), "{");
        Assert.Equal(Problem.DamagedRecord, Assert.Single(Computer.Records.All()).Problem);

        await Install(offer);
        // The folder that was in the way goes with the next run.
        await Installer(offer).MendAsync(Assert.Single(Computer.Records.All()).Product!, Stop);
        IsInstalled();
        Assert.Equal("mine", File.ReadAllText(Path.Combine(VersionFolder(), ".tool", "settings")));
    }

    [Fact]
    public async Task AFolderThatIsGoneCountsAsDamaged()
    {
        var offer = Make();
        await Install(offer);
        Directory.Delete(VersionFolder(), recursive: true);
        Assert.Equal(Problem.DamagedRecord, Assert.Single(Computer.Records.All()).Problem);
        await Install(offer);
        IsInstalled();
    }

    private sealed class PowerCut : Exception;
}
