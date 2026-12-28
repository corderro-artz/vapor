using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Cli.Screen;

namespace Vapor.Cli.Tests;

public sealed class ScreenTests
{
    private static string Render(string command, string? argument, bool color, int width = 100)
    {
        using var output = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Out = new AnsiConsoleOutput(output),
            Ansi = color ? AnsiSupport.Yes : AnsiSupport.No,
            ColorSystem = color ? ColorSystemSupport.TrueColor : ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,
        });
        console.Profile.Width = width;
        var result = new Query(command, argument, "win-x64").Run(Sample.Read());
        new TextScreen(console).Write(result);
        return output.ToString().Replace("\u001b", "<ESC>", StringComparison.Ordinal);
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
        var result = new Query("vapor", null, "win-x64").Run(catalog with { Products = [product] });
        using var output = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(output), Ansi = AnsiSupport.No });
        console.Profile.Width = 80;
        new TextScreen(console).Write(result);
        Assert.Contains("    " + product.Summary, output.ToString().Split(Environment.NewLine));
    }

    [Fact]
    public void NoBuildForThisSystem()
    {
        var item = Assert.Single(new Query("info", "other", "osx-arm64").Run(Sample.Read()).Items);
        Assert.Null(item.Newest);
        Assert.Contains("win-x64", Labels.Detail(item), StringComparison.Ordinal);
    }
}
