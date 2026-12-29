using System.Text;

namespace Vapor.Machine.Systems;

/// <summary>What says where a shell reads its start-up file.</summary>
internal sealed record Shell(string Home, string? Program, string? ZshFolder, string? ConfigFolder, bool Mac);

/// <summary>On Linux and macOS PATH is set in the start-up file of the shell. vapor adds one line, and marks it.
/// Only the line for this folder counts, so that another vapor's line stays.</summary>
/// <param name="folder">The folder with the commands.</param>
/// <param name="onPath">PATH names it already.</param>
/// <param name="shell">Where the files are.</param>
internal sealed class ProfilePath(string folder, bool onPath, Shell shell) : IUserPath
{
    private const string Mark = "# added by vapor";

    public bool Has() => onPath || Files().Any(IsMarked);

    public PathChange Add()
    {
        if (Has()) return new(false);
        if (Target() is not { } file) return new(false, Line(isFish: false));
        var text = File.Exists(file) ? File.ReadAllText(file) : "";
        var start = text.Length == 0 || text.EndsWith('\n') ? "" : "\n";
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.AppendAllText(file, $"{start}{Line(file.EndsWith(".fish", StringComparison.Ordinal))} {Mark}\n", new UTF8Encoding(false));
        return new(true);
    }

    public void Remove()
    {
        foreach (var file in Files().Where(IsMarked))
        {
            var kept = File.ReadAllText(file).Split('\n').Where(line => !IsMine(line.TrimEnd('\r')));
            File.WriteAllText(file, string.Join('\n', kept), new UTF8Encoding(false));
        }
    }

    private bool IsMarked(string file) => File.Exists(file) && File.ReadLines(file).Any(IsMine);

    private bool IsMine(string line) => line == $"{Line(isFish: false)} {Mark}" || line == $"{Line(isFish: true)} {Mark}";

    private string Bash => Path.Combine(shell.Home, shell.Mac ? ".bash_profile" : ".bashrc");

    private string Zsh => Path.Combine(shell.ZshFolder is { Length: > 0 } own ? own : shell.Home, ".zshrc");

    private string Fish => Path.Combine(shell.ConfigFolder is { Length: > 0 } own ? own : Path.Combine(shell.Home, ".config"),
        "fish", "config.fish");

    // Every file vapor may have written to, whatever the shell is now.
    private IEnumerable<string> Files() => [Bash, Zsh, Fish];

    private string? Target() => Path.GetFileName(shell.Program) switch
    {
        "bash" => Bash,
        "zsh" => Zsh,
        "fish" => Fish,
        _ => null,
    };

    // In single quotes nothing in a folder's name is read as a command.
    private string Line(bool isFish) => isFish
        ? $"fish_add_path '{folder.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal)}'"
        : $"export PATH='{folder.Replace("'", "'\\''", StringComparison.Ordinal)}':\"$PATH\"";
}
