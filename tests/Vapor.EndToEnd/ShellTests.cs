using System.Text.Json;
using System.Xml.Linq;
using Vapor.Tests;

namespace Vapor.EndToEnd;

public sealed class ShellTests
{
    [Fact]
    public async Task VersionIsAloneOnOneLine()
    {
        var run = await VaporProgram.RunAsync("--version");

        var version = XDocument.Parse(Repository.Read("Directory.Build.props")).Descendants("Version").Single().Value;
        Assert.Equal(version + Environment.NewLine, run.Output);
        Assert.Contains("VAPOR_CATALOG", run.Errors, StringComparison.Ordinal);
        Assert.Equal(0, run.Exit);
    }

    [Fact]
    public async Task SomethingTypedWrongIsCode2()
    {
        var run = await VaporProgram.RunAsync("--no-such-option");

        Assert.Contains("--no-such-option", run.Errors, StringComparison.Ordinal);
        Assert.Equal(2, run.Exit);
    }

    [Fact]
    public async Task WithoutACommandItSaysWhatItIs()
    {
        var run = await VaporProgram.RunAsync();

        Assert.Contains("vapor  Vaporsoft products", run.Output, StringComparison.Ordinal);
        Assert.Contains("tool", run.Output, StringComparison.Ordinal);
        Assert.Contains("lib", run.Output, StringComparison.Ordinal);
        Assert.Contains("skin", run.Output, StringComparison.Ordinal);
        Assert.Contains("site", run.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("\u001b", run.Output, StringComparison.Ordinal);
        Assert.Equal(0, run.Exit);
    }

    [Theory]
    [InlineData("vapor", 5)]
    [InlineData("search", 2)]
    [InlineData("info", 1)]
    public async Task CommandsReturnOneJsonObjectOffline(string command, int count)
    {
        var run = command switch
        {
            "search" => await VaporProgram.RunAsync("search", "APP", "--json", "--offline"),
            "info" => await VaporProgram.RunAsync("info", "example/tool@1.10.0", "--json", "--offline"),
            _ => await VaporProgram.RunAsync("--json", "--offline"),
        };
        Assert.Equal(0, run.Exit);
        Assert.Contains("VAPOR_CATALOG", run.Errors, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(run.Output);
        var root = document.RootElement;
        Assert.Equal(command, root.GetProperty("command").GetString());
        Assert.True(root.GetProperty("ok").GetBoolean());
        var results = root.GetProperty("results");
        Assert.Equal(count, results.GetArrayLength());
        Assert.Equal(JsonValueKind.Null, results[0].GetProperty("installed").ValueKind);
        if (command == "info") Assert.Equal("Forgets its settings", results[0].GetProperty("pulled").GetProperty("1.10.0").GetString());
    }

    [Fact]
    public async Task NothingFoundIsCode3()
    {
        var run = await VaporProgram.RunAsync("search", "absent", "--json");
        Assert.Equal(3, run.Exit);
        using var data = JsonDocument.Parse(run.Output);
        Assert.False(data.RootElement.GetProperty("ok").GetBoolean());
        Assert.Equal("no-such-product", data.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task BadHeaderStopsTheCommand()
    {
        var run = await VaporProgram.RunAtAsync(Repository.PathOf("tests/contract/a-newer-catalog-format"), "--json");
        Assert.Equal(1, run.Exit);
        using var data = JsonDocument.Parse(run.Output);
        Assert.Equal("newer-format", data.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task PulledVersionHasAReason()
    {
        var run = await VaporProgram.RunAtAsync(Repository.PathOf("tests/contract/good"), "info", "tool", "--offline");
        Assert.Equal(0, run.Exit);
        Assert.Contains("Forgets its settings", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BadFileIsNamedOnStandardError()
    {
        var root = Directory.CreateTempSubdirectory("vapor-test-");
        try
        {
            File.Copy(Repository.PathOf("tests/contract/good/catalog.json"), Path.Combine(root.FullName, "catalog.json"));
            var folder = root.CreateSubdirectory("packages/tool");
            File.Copy(Repository.PathOf("tests/contract/good/packages/tool/about.json"), Path.Combine(folder.FullName, "about.json"));
            File.Copy(Repository.PathOf("tests/contract/good/packages/tool/1.10.0.json"), Path.Combine(folder.FullName, "1.10.0.json"));
            File.Copy(Repository.PathOf("tests/contract/no-hash/packages/tool/1.2.0.json"), Path.Combine(folder.FullName, "1.2.0.json"));
            var run = await VaporProgram.RunAtAsync(root.FullName, "--json");
            Assert.Equal(0, run.Exit);
            Assert.Contains("packages/tool/1.2.0.json", run.Errors, StringComparison.Ordinal);
            using var data = JsonDocument.Parse(run.Output);
            Assert.Equal("tool", data.RootElement.GetProperty("results")[0].GetProperty("id").GetString());
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
