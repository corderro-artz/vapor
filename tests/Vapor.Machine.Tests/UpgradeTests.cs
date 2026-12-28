using Vapor.Core.Plans;

namespace Vapor.Machine.Tests;

public sealed class UpgradeTests : ChangeCase
{
    [Fact]
    public async Task GoesBesideAndKeepsTheSettings()
    {
        var (one, two) = await Installed();
        await Upgrade(two);
        Is("2.0.0", before: "1.0.0");
        Assert.Equal("mine", await File.ReadAllTextAsync(Path.Combine(VersionFolder(version: "2.0.0"), ".tool", "settings"), Stop));
        Assert.Empty(Directory.GetFiles(Folders.Cache));
        Assert.Equal(["1.0.0", "2.0.0"], Versions());

        await Upgrade(Version("3.0.0").After(two.After(one)));
        Is("3.0.0", before: "2.0.0");
        Assert.Equal(["2.0.0", "3.0.0"], Versions());
    }

    [Theory]
    [InlineData("lock")]
    [InlineData("download")]
    [InlineData("unpack")]
    [InlineData("link")]
    [InlineData("rename")]
    public async Task StoppedBeforeTheRecordItIsTheOldVersion(string step)
    {
        var (_, two) = await Installed();
        await Assert.ThrowsAsync<PowerCut>(() => Upgrade(two, Cut(step)));
        Is("1.0.0", before: null);

        await Upgrade(two);
        Is("2.0.0", before: "1.0.0");
        Assert.Equal("mine", await File.ReadAllTextAsync(Settings, Stop));
    }

    [Theory]
    [InlineData("record")]
    [InlineData("commands")]
    [InlineData("shortcuts")]
    public async Task StoppedAfterTheRecordItIsTheNewVersion(string step)
    {
        var (_, two) = await Installed();
        await Assert.ThrowsAsync<PowerCut>(() => Upgrade(two, Cut(step)));
        await Mend(two);
        Is("2.0.0", before: "1.0.0");
        Assert.Equal("mine", await File.ReadAllTextAsync(Settings, Stop));
    }

    [Fact]
    public async Task ANamedVersionIsSwitchedToAlsoWhenItIsOlder()
    {
        var one = Version("1.0.0");
        var two = Version("2.0.0").After(one);
        await Install(two);
        await Change(one.After(two), one.After(two).Request with { Exact = one.Request.Product.Versions[0].Version });
        Is("1.0.0", before: "2.0.0");

        var back = two.Request with { Exact = two.Request.Product.Versions[0].Version };
        Assert.True(Outlook(back) is SwitchPlan);
        await Change(two, back);
        Is("2.0.0", before: "1.0.0");
    }

    /// <summary>A copy of the shortcut that the person pinned to the taskbar follows the version.</summary>
    [Fact]
    public async Task APinnedShortcutFollows()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("Only Windows pins a copy of a shortcut.");
            return;
        }
        var (_, two) = await Installed();
        Directory.CreateDirectory(Folders.Pins);
        var pin = Path.Combine(Folders.Pins, "pinned.lnk");
        File.Copy(Path.Combine(Folders.Shortcuts, "The tool.lnk"), pin);

        await Upgrade(two);
        Assert.Equal(Computer.Shortcut("The tool").Program, Vapor.Machine.Systems.Windows.ShellLink.Read(pin));
    }
}
