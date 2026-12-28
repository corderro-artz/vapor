using Spectre.Console;

namespace Vapor.Cli.Tests;

/// <summary>A pretend terminal that keeps everything it was sent.</summary>
internal static class Terminal
{
    internal static string Render(Action<IAnsiConsole> write, bool color = false, int width = 100)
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
        write(console);
        return output.ToString().Replace("\u001b", "<ESC>", StringComparison.Ordinal);
    }
}
