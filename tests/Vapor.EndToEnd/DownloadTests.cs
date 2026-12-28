using System.Diagnostics;

namespace Vapor.EndToEnd;

/// <summary>The native vapor and a real https server. One at a time, because there is one port 443.</summary>
public sealed class DownloadTests : IDisposable
{
    private const string Catalog = Shop.Address + "catalog.tar.gz";

    private readonly Home _home = new();
    private readonly Shop _shop = new();

    public void Dispose() => _home.Dispose();

    private Task<Run> OnlineAsync(params string[] arguments) => VaporProgram.RunAsync(VaporProgram.Start(Catalog, _home.Path, arguments));

    [Fact]
    public async Task InstallsFromTheServer()
    {
        _shop.Add("tool", Shop.Pack(true));
        await using var server = await Server.OpenAsync(_shop);
        var run = await OnlineAsync("install", "tool");
        Assert.True(run.Exit == 0, run.Errors);
        Assert.Contains("is installed", run.Output, StringComparison.Ordinal);
        Assert.Contains("tool", (await OnlineAsync("list")).Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task KilledHalfwayItGoesOnWhereItStopped()
    {
        _shop.Add("tool", Shop.Pack(true));
        await using var server = await Server.OpenAsync(_shop);
        server.Answers.HangsOnce = true;
        using (var process = Process.Start(VaporProgram.Start(Catalog, _home.Path, "install", "tool"))!)
        {
            await server.Answers.Hanging.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
            await HasPartAsync();
            process.Kill();
            await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        }
        _home.HasNothingOf("tool");
        var run = await OnlineAsync("install", "tool");
        Assert.True(run.Exit == 0, run.Errors);
        Assert.Contains(server.Answers.Asked, asked => asked.StartsWith("files/tool.zip bytes=", StringComparison.Ordinal));
    }

    private async Task HasPartAsync()
    {
        for (var count = 0; count < 100; count++)
        {
            if (Directory.Exists(_home.At("cache"))
                && Directory.GetFiles(_home.At("cache"), "*.part").Any(file => new FileInfo(file).Length != 0)) return;
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }
        Assert.Fail("Nothing was downloaded.");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task ADownloadOfAnotherSizeIsRefused(int more)
    {
        var archive = Shop.Pack(true);
        _shop.Add("tool", archive, size: archive.Length + more);
        await using var server = await Server.OpenAsync(_shop);
        await IsRefusedAsync("wrong-size", 4);
    }

    [Fact]
    public async Task ADownloadWithAnotherHashIsRefused()
    {
        _shop.Add("tool", Shop.Pack(true), sha256: new string('a', 64));
        await using var server = await Server.OpenAsync(_shop);
        await IsRefusedAsync("hash-mismatch", 4);
    }

    [Fact]
    public async Task AFileThatIsGoneIsSaidSo()
    {
        _shop.Add("tool", Shop.Pack(true));
        _shop.Files.Clear();
        await using var server = await Server.OpenAsync(_shop);
        await IsRefusedAsync("download-missing", 1);
    }

    private async Task IsRefusedAsync(string code, int exit)
    {
        var run = await OnlineAsync("install", "tool", "--json");
        Assert.True(run.Exit == exit, run.Errors + run.Output);
        Assert.Equal(code, Assert.Single(Home.Results(run)).GetProperty("error").GetProperty("code").GetString());
        _home.HasNothingOf("tool");
    }
}
