using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Machine.Kinds;

namespace Vapor.Machine.Tests;

public sealed class RemoveTests : InstallCase
{
    private static readonly ProductId s_tool = ProductId.Parse("tool")!.Value;

    private string Settings => Path.Combine(Kept, "settings");

    [Fact]
    public async Task TakesEverythingButWhatIsKept()
    {
        await InstallWithSettings();
        var removed = await Remove();
        Assert.Equal("1.0.0", removed.Installed!.Current.Version.ToString());
        Assert.Equal(KeptRoot, removed.Kept?.Path);
        IsGone();
        Assert.Equal("mine", await File.ReadAllTextAsync(Settings, Stop));
    }

    [Fact]
    public async Task PurgeTakesWhatIsKeptToo()
    {
        await InstallWithSettings();
        await Remove(purge: true);
        IsGone();
        Assert.False(Directory.Exists(KeptRoot));
    }

    [Fact]
    public async Task PurgeWorksAfterTheProductIsGone()
    {
        await InstallWithSettings();
        await Remove();
        var there = Look();
        Assert.Null(there.Installed);
        Assert.Equal(4, there.Kept?.Size);

        await Remove(purge: true);
        Assert.False(Directory.Exists(KeptRoot));
    }

    [Fact]
    public async Task KnowsWhatIsOrWasHere()
    {
        Assert.Empty(Remover().Known());
        await InstallWithSettings();
        Assert.Equal(["vaporsoft/tool"], Remover().Known());
        await Remove();
        Assert.Equal(["vaporsoft/tool"], Remover().Known());
        await Remove(purge: true);
        Assert.Empty(Remover().Known());
    }

    [Fact]
    public async Task WhatWasNeverThereIsNothingToDo()
    {
        var removed = await Remove(purge: true);
        Assert.Null(removed.Installed);
        Assert.Null(removed.Kept);
    }

    [Theory]
    [InlineData("record")]
    [InlineData("commands")]
    [InlineData("shortcuts")]
    public async Task StoppedAfterTheRecordTheNextRunFinishesIt(string step)
    {
        await InstallWithSettings();
        await Assert.ThrowsAsync<PowerCut>(() => Remove(reached: Cut(step)));
        Assert.Empty(Computer.Records.All());

        await Remove();
        IsGone();
        Assert.Equal("mine", await File.ReadAllTextAsync(Settings, Stop));
    }

    [Fact]
    public async Task StoppedBeforeTheRecordItIsStillInstalled()
    {
        await InstallWithSettings();
        await Assert.ThrowsAsync<PowerCut>(() => Remove(reached: Cut("lock")));
        IsInstalled();
    }

    [Fact]
    public async Task NotWhileItsProgramRuns()
    {
        await InstallWithSettings();
        using (RunningProgram.In(Path.Combine(VersionFolder(), "cli")))
        {
            Assert.True(Remover().Look("vaporsoft", s_tool) is Problem problem && problem == Problem.InUse);
            var refused = await Assert.ThrowsAsync<ProblemException>(() => Remove(purge: true));
            Assert.Equal(Problem.InUse, refused.Problem);
        }
        Assert.NotNull(Assert.Single(Computer.Records.All()).Product);
        Assert.True(Computer.Command("tool").Exists);
        Assert.True(File.Exists(Settings));
    }

    [Fact]
    public async Task ADamagedRecordIsMendedFirst()
    {
        await InstallWithSettings();
        File.WriteAllText(Path.Combine(Folders.Root, "state", "vaporsoft", "tool.json"), "{");
        var problem = await Assert.ThrowsAsync<ProblemException>(() => Remove(purge: true));
        Assert.Equal(Problem.DamagedRecord, problem.Problem);
        Assert.True(Directory.Exists(VersionFolder()));
        Assert.True(Computer.Command("tool").Exists);
        Assert.True(File.Exists(Settings));
    }

    [Fact]
    public async Task OtherProductsStay()
    {
        await Install(Make("older"));
        await Install(Make(), allowClash: true);
        await Remove();
        Assert.False(Computer.Command("tool").Exists);
        Assert.True(Directory.Exists(VersionFolder("older")));
        Assert.Equal("older", Assert.Single(Computer.Records.All()).Id.ToString());
        if (!OperatingSystem.IsMacOS()) Assert.True(Computer.Shortcut("The tool").Exists);
    }

    [Fact]
    public async Task WhatVaporDidNotMakeStays()
    {
        await InstallWithSettings();
        var other = Path.Combine(Folders.Commands, Program("other"));
        File.WriteAllText(other, "somebody else's");
        await Remove();
        Assert.Equal("somebody else's", await File.ReadAllTextAsync(other, Stop));
    }

    /// <summary>A person may make a short name of their own for a program that vapor installed.</summary>
    [Fact]
    public async Task ACommandOfYourOwnStaysWhileTheProductDoes()
    {
        var offer = Make();
        await Install(offer);
        var program = Computer.Command("tool").Program!;
        var own = Path.Combine(Folders.Commands, Program("mine"));
        if (OperatingSystem.IsWindows())
        {
            File.WriteAllText(own, "launcher");
            File.WriteAllText(Path.ChangeExtension(own, ".target"), program);
        }
        else File.CreateSymbolicLink(own, program);

        await Installer(offer).MendAsync(Assert.Single(Computer.Records.All()).Product!, Stop);
        Assert.True(Computer.Command("mine").Exists);
    }

    [Fact]
    public async Task NotEvenWhatIsKeptWhileAProgramRuns()
    {
        await InstallWithSettings();
        await Assert.ThrowsAsync<PowerCut>(() => Remove(reached: Cut("record")));
        using (RunningProgram.In(Path.Combine(VersionFolder(), "cli")))
        {
            var refused = await Assert.ThrowsAsync<ProblemException>(() => Remove(purge: true));
            Assert.Equal(Problem.InUse, refused.Problem);
        }
        Assert.True(File.Exists(Settings));
    }

    private string KeptRoot => Path.GetDirectoryName(Kept)!;

    private async Task InstallWithSettings()
    {
        await Install(Make());
        File.WriteAllText(Settings, "mine");
    }

    private static Action<string> Cut(string step) => reached =>
    {
        if (reached == step) throw new PowerCut();
    };

    private Removable Look() =>
        Remover().Look("vaporsoft", s_tool) is Removable there ? there : throw new InvalidOperationException("There is a problem.");

    private Task<Removable> Remove(bool purge = false, Action<string>? reached = null) =>
        Remover(reached).RemoveAsync("vaporsoft", s_tool, purge, Stop);

    private void IsGone()
    {
        Assert.Empty(Computer.Records.All());
        Assert.False(Directory.Exists(Path.GetDirectoryName(VersionFolder())));
        Assert.False(Computer.Command("tool").Exists);
        Assert.False(Computer.Shortcut("The tool").Exists);
        Assert.Empty(Directory.GetFileSystemEntries(Folders.Commands));
    }

    private sealed class PowerCut : Exception;
}
