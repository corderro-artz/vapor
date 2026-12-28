namespace Vapor.EndToEnd;

/// <summary>The native vapor takes a made-up app off again.</summary>
public sealed class RemoveTests : IDisposable
{
    private readonly Home _home = new();
    private readonly Shop _shop = new();

    public void Dispose() => _home.Dispose();

    private string Settings => _home.At("keep", "vaporsoft", "tool", ".settings", "mine");

    private async Task InstallAsync()
    {
        _shop.Add("tool", Shop.Pack(true));
        _home.Fill(_shop);
        var run = await _home.OfflineAsync("install", "tool");
        Assert.True(run.Exit == 0, run.Errors + run.Output);
        File.WriteAllText(Settings, "yes");
    }

    private static string Action(Run run)
    {
        var result = Assert.Single(Home.Results(run));
        return $"{result.GetProperty("product")} {result.GetProperty("action")}";
    }

    [Fact]
    public async Task RemovesAndKeepsTheSettings()
    {
        await InstallAsync();
        var run = await _home.OfflineAsync("remove", "tool", "--json");
        Assert.True(run.Exit == 0, run.Errors + run.Output);
        Assert.Equal("vaporsoft/tool removed", Action(run));
        _home.HasNothingOf("tool");
        Assert.False(OperatingSystem.IsMacOS() ? false : Directory.EnumerateFiles(_home.At("shortcuts")).Any());
        Assert.True(File.Exists(Settings));
        Assert.Empty(Home.Results(await _home.OfflineAsync("list", "--json")));
        Assert.Equal("vaporsoft/tool unchanged", Action(await _home.OfflineAsync("uninstall", "tool", "--json")));
    }

    [Fact]
    public async Task PurgeNeedsAYesWhenNobodyIsThere()
    {
        await InstallAsync();
        var refused = await _home.OfflineAsync("remove", "tool", "--purge");
        Assert.Equal(5, refused.Exit);
        Assert.True(File.Exists(_home.Command("tool")));

        var run = await _home.OfflineAsync("remove", "tool", "--purge", "--yes");
        Assert.True(run.Exit == 0, run.Errors + run.Output);
        _home.HasNothingOf("tool");
        Assert.False(Directory.Exists(_home.At("keep", "vaporsoft", "tool")));
    }

    [Fact]
    public async Task ADryRunChangesNothing()
    {
        await InstallAsync();
        var run = await _home.OfflineAsync("remove", "tool", "--purge", "--dry-run");
        Assert.Equal(0, run.Exit);
        Assert.Contains("would be removed", run.Output, StringComparison.Ordinal);
        Assert.True(File.Exists(_home.Command("tool")));
        Assert.True(File.Exists(Settings));
    }

    [Theory]
    [InlineData("absent", 3)]
    [InlineData("tool@1.0.0", 2)]
    public async Task ANameThatDoesNotFit(string name, int code)
    {
        await InstallAsync();
        Assert.Equal(code, (await _home.OfflineAsync("remove", name)).Exit);
    }
}
