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
        Assert.Empty(run.Errors);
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

        Assert.StartsWith("vapor ", run.Output, StringComparison.Ordinal);
        Assert.Equal(0, run.Exit);
    }
}
