using System.IO.Compression;

namespace Vapor.EndToEnd;

/// <summary>The native vapor puts itself in place and takes itself off. PATH is left alone.</summary>
public sealed class SetupTests : IDisposable
{
    private readonly Home _home = new();

    public void Dispose() => _home.Dispose();

    private static string Action(Run run) => Assert.Single(Home.Results(run)).GetProperty("action").GetString()!;

    [Fact]
    public async Task PutsItselfInPlaceAndTakesItselfOff()
    {
        var check = await _home.OfflineAsync("setup", "--check", "--no-path");
        Assert.True(check.Exit == 1, check.Errors + check.Output);
        Assert.False(File.Exists(_home.Command("vaporsoft")));

        var setup = await _home.OfflineAsync("setup", "--no-path", "--allow-clash", "--json");
        Assert.True(setup.Exit == 0, setup.Errors + setup.Output);
        Assert.Equal("installed", Action(setup));
        Assert.Equal(0, (await _home.OfflineAsync("setup", "--check", "--no-path")).Exit);

        // The command that was made starts the copy, and the copy says which version it is.
        var version = await _home.RunCommandAsync("vaporsoft", "--version");
        Assert.True(version.Exit == 0, version.Errors + version.Output);

        // The copy takes itself off while it runs.
        var remove = await _home.RunCommandAsync("vaporsoft", "remove", "vapor", "--json", "--offline");
        Assert.True(remove.Exit == 0, remove.Errors + remove.Output);
        Assert.False(File.Exists(_home.Command("vapor")));
        Assert.False(File.Exists(_home.Command("vaporsoft")));
        Assert.False(Directory.Exists(_home.At("apps", "vaporsoft", "vapor")));
    }

    /// <summary>The vapor to upgrade to: the same program, listed as a much newer version.</summary>
    private static byte[] Archive()
    {
        var folder = Path.GetDirectoryName(VaporProgram.Launcher)!;
        var files = OperatingSystem.IsWindows() ? new[] { "vapor.exe", "vapor-launcher.exe" } : ["vapor"];
        return Shop.Pack(OperatingSystem.IsWindows(), empty: true,
            extraTar: tar => Array.ForEach(files, file => tar.WriteEntry(Path.Combine(folder, file), file)),
            extraZip: zip => Array.ForEach(files, file => zip.CreateEntryFromFile(Path.Combine(folder, file), file)));
    }

    private async Task<string> InstalledVersionAsync()
    {
        var list = await _home.RunCommandAsync("vaporsoft", "list", "--json", "--offline");
        Assert.True(list.Exit == 0, list.Errors + list.Output);
        return Assert.Single(Home.Results(list)).GetProperty("version").GetString()!;
    }

    [Fact]
    public async Task UpgradesAndRollsBackItself()
    {
        var shop = new Shop();
        shop.AddVapor("99.0.0", Archive());
        _home.Fill(shop);
        var setup = await _home.OfflineAsync("setup", "--no-path", "--allow-clash");
        Assert.True(setup.Exit == 0, setup.Errors + setup.Output);
        var first = await InstalledVersionAsync();

        var upgrade = await _home.RunCommandAsync("vaporsoft", "upgrade", "vapor", "--offline", "--json");
        Assert.True(upgrade.Exit == 0, upgrade.Errors + upgrade.Output);
        Assert.Equal("99.0.0", await InstalledVersionAsync());

        var back = await _home.RunCommandAsync("vaporsoft", "rollback", "vapor", "--offline", "--json");
        Assert.True(back.Exit == 0, back.Errors + back.Output);
        Assert.Equal(first, await InstalledVersionAsync());
    }

    [Fact]
    public async Task AHashThatIsNoneIsWrongUse() =>
        Assert.Equal(2, (await _home.OfflineAsync("setup", "--no-path", "--sha256", "abc")).Exit);
}
