using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core.Versions;

namespace Vapor.Cli.Tests;

public sealed class ScreenTests
{
    private static string Render(string command, string? argument, bool color, int width = 100)
    {
        var result = new Query(command, argument, "win-x64", (_, _) => null).Run(Sample.Read());
        return Terminal.Render(console => new TextScreen(console).Write(result), color, width);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Products(bool color) => Verify(Render("vapor", null, color));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Search(bool color) => Verify(Render("search", "LIBRARY", color));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Info(bool color) => Verify(Render("info", "example/tool@1.10.0", color));

    [Fact]
    public Task Narrow() => Verify(Render("vapor", null, false, 40));

    [Fact]
    public void LongSummariesUseTheirOwnLine()
    {
        var catalog = Sample.Read();
        var product = catalog.Products[0] with { Summary = new string('a', 65) };
        var result = new Query("vapor", null, "win-x64", (_, _) => null).Run(catalog with { Products = [product] });
        using var output = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(output), Ansi = AnsiSupport.No });
        console.Profile.Width = 80;
        new TextScreen(console).Write(result);
        Assert.Contains("    " + product.Summary, output.ToString().Split(Environment.NewLine));
    }

    [Theory]
    [InlineData("1.2.0", "installed")]
    [InlineData("1.0.0", "1.0.0 installed")]
    public void SaysWhatIsInstalled(string version, string expected)
    {
        var item = Assert.Single(new Query("info", "tool", "win-x64", (_, _) => SemVersion.Parse(version)).Run(Sample.Read()).Items);
        Assert.Equal(expected, Labels.Detail(item));
    }

    [Fact]
    public void NoBuildForThisSystem()
    {
        var item = Assert.Single(new Query("info", "other", "osx-arm64", (_, _) => null).Run(Sample.Read()).Items);
        Assert.Null(item.Newest);
        Assert.Contains("win-x64", Labels.Detail(item), StringComparison.Ordinal);
    }
}
