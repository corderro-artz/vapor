using System.Text;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Systems;

/// <summary>Shortcuts are small text files that every desktop reads.</summary>
internal sealed class LinuxSystem(Folders folders) : UnixSystem(folders)
{
    /// <summary>A line of our own, which desktops ignore. It says that vapor made the file, and for what.</summary>
    private const string Mark = "X-Vapor-Program=";

    private readonly Folders _folders = folders;

    public override bool CanMakeShortcuts => true;

    public override Slot Shortcut(string name)
    {
        var path = PathOf(name);
        if (!Path.Exists(path)) return default;
        var line = File.ReadLines(path).FirstOrDefault(line => line.StartsWith(Mark, StringComparison.Ordinal));
        return new(true, line is null ? null : Unescape(line[Mark.Length..]));
    }

    public override IEnumerable<Made> Shortcuts() => Directory.Exists(_folders.Shortcuts)
        ? Directory.EnumerateFiles(_folders.Shortcuts, "vapor-*.desktop")
            .Select(path => Path.GetFileNameWithoutExtension(path)["vapor-".Length..])
            .Select(name => new Made(name, Shortcut(name).Program))
        : [];

    public override void DeleteShortcut(string name) => File.Delete(PathOf(name));

    public override void MakeShortcut(Shortcut shortcut)
    {
        Directory.CreateDirectory(_folders.Shortcuts);
        var path = PathOf(shortcut.Name);
        File.WriteAllText(path + ".new", $"""
            [Desktop Entry]
            Type=Application
            Name={Escape(shortcut.Name)}
            Exec={Escape(Quote(shortcut.Program))}
            Path={Escape(Path.GetDirectoryName(shortcut.Program)!)}
            Terminal=false
            {Mark}{Escape(shortcut.Program)}

            """.ReplaceLineEndings("\n"), new UTF8Encoding(false));
        File.Move(path + ".new", path, overwrite: true);
    }

    private string PathOf(string name) => Path.Combine(_folders.Shortcuts, $"vapor-{name}.desktop");

    // A path can hold anything, also a line end.
    private static string Escape(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("\n", "\\n", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal);

    private static string Unescape(string value)
    {
        var result = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '\\' || i + 1 == value.Length) result.Append(value[i]);
            else result.Append(value[++i] switch { 'n' => '\n', 'r' => '\r', var other => other });
        }
        return result.ToString();
    }

    /// <summary>One argument, in the words of the desktop entry standard. A % would otherwise mean a file to open.</summary>
    private static string Quote(string program)
    {
        var result = new StringBuilder("\"");
        foreach (var letter in program)
        {
            if (letter is '"' or '`' or '$' or '\\') result.Append('\\');
            result.Append(letter);
            if (letter == '%') result.Append('%');
        }
        return result.Append('"').ToString();
    }
}
