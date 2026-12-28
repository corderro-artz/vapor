using System.Diagnostics;
using System.Text.Json;

namespace Vapor.EndToEnd;

/// <summary>The native vapor installs made-up apps into a home of its own.</summary>
public sealed class InstallTests : IDisposable
{
    private readonly Home _home = new();
    private readonly Shop _shop = new();

    public void Dispose() => _home.Dispose();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InstallsRunsAndLists(bool zip)
    {
        _shop.Add("tool", Shop.Pack(zip));
        _home.Fill(_shop);
        var run = await _home.OfflineAsync("install", "tool", "--json");
        Assert.True(run.Exit == 0, run.Errors + run.Output);
        var result = Assert.Single(Home.Results(run));
        Assert.Equal("vaporsoft/tool installed 1.0.0",
            $"{result.GetProperty("product")} {result.GetProperty("action")} {result.GetProperty("version")}");
        Assert.Equal(JsonValueKind.Null, result.GetProperty("previous").ValueKind);

        Assert.Equal(["two words", "\"", "%PATH%"], await StartAsync("tool", "two words", "\"", "%PATH%"));
        Assert.Empty(Directory.GetFiles(_home.At("cache")));
        if (!OperatingSystem.IsMacOS()) Assert.StartsWith("tool app.", Path.GetFileName(Assert.Single(Directory.GetFiles(_home.At("shortcuts")))), StringComparison.Ordinal);

        var listed = Assert.Single(Home.Results(await _home.OfflineAsync("list", "--json")));
        Assert.Equal("1.0.0", listed.GetProperty("version").GetString());
        Assert.Equal(JsonValueKind.Null, listed.GetProperty("note").ValueKind);
        Assert.Equal("1.0.0", Assert.Single(Home.Results(await _home.OfflineAsync("info", "tool", "--json"))).GetProperty("installed").GetString());
        Assert.Contains("already installed", (await _home.OfflineAsync("install", "tool")).Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WhatTheAppKeepsOutlivesItsFolder()
    {
        _shop.Add("tool", Shop.Pack(true));
        _home.Fill(_shop);
        await _home.OfflineAsync("install", "tool");
        var version = _home.At("apps", "vaporsoft", "tool", "1.0.0");
        File.WriteAllText(Path.Combine(version, ".settings", "mine"), "yes");
        Directory.Delete(version, recursive: true);
        Assert.Equal("damaged-record", Assert.Single(Home.Results(await _home.OfflineAsync("list", "--json"))).GetProperty("note").GetString());

        _home.Fill(_shop);
        Assert.Equal(0, (await _home.OfflineAsync("install", "tool")).Exit);
        Assert.Equal("yes", File.ReadAllText(Path.Combine(version, ".settings", "mine")));
    }

    [Fact]
    public async Task ADryRunChangesNothing()
    {
        _shop.Add("tool", Shop.Pack(true));
        _home.Fill(_shop);
        var run = await _home.OfflineAsync("install", "tool", "--dry-run");
        Assert.Equal(0, run.Exit);
        Assert.Contains("would be installed", run.Output, StringComparison.Ordinal);
        Assert.Equal(["cache"], Directory.GetFileSystemEntries(_home.Path).Select(Path.GetFileName));
    }

    [Fact]
    public async Task OneFailureLeavesTheOtherProductsAlone()
    {
        _shop.Add("bad", Shop.Pack(true, empty: true));
        _shop.Add("tool", Shop.Pack(true));
        _home.Fill(_shop);
        var run = await _home.OfflineAsync("install", "absent", "bad", "tool", "--json");
        Assert.Equal(3, run.Exit);
        Assert.Equal(["failed", "failed", "installed"], Home.Results(run).Select(result => result.GetProperty("action").GetString()));
        Assert.False(JsonElement.Parse(run.Output).GetProperty("ok").GetBoolean());
        // The code is that of the first failure.
        Assert.Equal(1, (await _home.OfflineAsync("install", "tool@2.0.0", "absent")).Exit);
    }

    [Fact]
    public async Task ACommandThatIsTakenNeedsAYes()
    {
        _shop.Add("tool", Shop.Pack(true));
        _home.Fill(_shop);
        var other = Directory.CreateDirectory(_home.At("other")).FullName;
        File.Copy(s_program, Path.Combine(other, OperatingSystem.IsWindows() ? "tool.exe" : "tool"));
        ProcessStartInfo Start(params string[] arguments)
        {
            var start = VaporProgram.Start(_home.Catalog, _home.Path, [.. arguments, "--offline"]);
            start.Environment["PATH"] = other;
            return start;
        }

        var run = await VaporProgram.RunAsync(Start("install", "tool", "--yes"));
        Assert.Equal(5, run.Exit);
        Assert.Contains(other, run.Errors, StringComparison.Ordinal);
        _home.HasNothingOf("tool");
        Assert.Equal(0, (await VaporProgram.RunAsync(Start("install", "tool", "--allow-clash"))).Exit);
    }

    private static readonly string s_program = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "StandIn.exe" : "StandIn");

    private async Task<IEnumerable<string?>> StartAsync(string command, params string[] arguments)
    {
        var start = new ProcessStartInfo(_home.Command(command), arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        var run = await VaporProgram.RunAsync(start);
        Assert.Equal(0, run.Exit);
        return JsonElement.Parse(run.Output).GetProperty("args").EnumerateArray().Select(argument => argument.GetString()).ToArray();
    }
}
