using Spectre.Console;
using Vapor.Core.Safety;

namespace Vapor.Cli.Screen;

/// <summary>Plain lines with one accent. Everything shown goes through here, so nothing can move the cursor or change colours.</summary>
internal sealed class Lines(IAnsiConsole console)
{
    internal bool Narrow => console.Profile.Width < 64;

    internal Style Accent { get; } = new(console.Profile.Capabilities.ColorSystem == ColorSystem.Standard ? Color.Red : new Color(214, 60, 82));

    /// <summary>The mark in front of what matters most. The rest of the line comes after it.</summary>
    internal void Square() => console.Write(new Text(Narrow ? "# " : "■ ", Accent));

    internal void Line(string value = "")
    {
        var text = SafeText.Display(value);
        if (text.Length > console.Profile.Width && text.TrimStart().Length > console.Profile.Width) text = text.TrimStart();
        // Not through Text, which breaks a line at the width of the terminal, or at 80 in a file. That would cut paths and hashes in two.
        console.Profile.Out.Writer.WriteLine(text);
    }

    internal void Headline(string value)
    {
        Square();
        Line(value);
    }

    /// <summary>A product as people type it. Only those of other catalogs need the name of theirs.</summary>
    internal static string Short(string name) =>
        name.StartsWith("vaporsoft/", StringComparison.Ordinal) ? name["vaporsoft/".Length..] : name;
}
