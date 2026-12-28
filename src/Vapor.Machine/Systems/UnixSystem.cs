using Vapor.Machine.Installed;

namespace Vapor.Machine.Systems;

/// <summary>What Linux and macOS have in common: symbolic links.</summary>
internal abstract class UnixSystem(Folders folders) : ISystem
{
    public bool CanMakeCommands => true;

    public abstract bool CanMakeShortcuts { get; }

    public IReadOnlyList<string> Endings { get; } = [""];

    public string CommandPath(string name) => Path.Combine(folders.Commands, name);

    public Slot Command(string name)
    {
        // For a link this is about the link itself, also when it leads nowhere.
        var file = new FileInfo(CommandPath(name));
        return new(file.LinkTarget is not null || Path.Exists(file.FullName), file.LinkTarget);
    }

    public void MakeCommand(string name, string program)
    {
        Directory.CreateDirectory(folders.Commands);
        var fresh = Path.Combine(folders.Commands, $".{name}-{Path.GetRandomFileName()}");
        File.CreateSymbolicLink(fresh, program);
        File.Move(fresh, CommandPath(name), overwrite: true);
    }

    // The folder is shared with other programs. Only a link can be one of vapor's.
    public IEnumerable<Made> Commands() => Directory.Exists(folders.Commands)
        ? Directory.EnumerateFileSystemEntries(folders.Commands)
            .Select(path => new Made(Path.GetFileName(path), new FileInfo(path).LinkTarget)).Where(made => made.Program is not null)
        : [];

    public void DeleteCommand(string name) => File.Delete(CommandPath(name));

    public abstract Slot Shortcut(string name);

    public abstract IEnumerable<Made> Shortcuts();

    public abstract void DeleteShortcut(string name);

    public abstract void MakeShortcut(Shortcut shortcut);

    // Nothing keeps a copy of a shortcut.
    public void MovePins(Shortcut shortcut, Predicate<string> isOld)
    {
    }

    public void LinkFolder(string link, string target) => Directory.CreateSymbolicLink(link, target);
}

/// <summary>Format 1 has no shortcuts for macOS.</summary>
internal sealed class MacSystem(Folders folders) : UnixSystem(folders)
{
    public override bool CanMakeShortcuts => false;

    public override Slot Shortcut(string name) => default;

    public override IEnumerable<Made> Shortcuts() => [];

    public override void DeleteShortcut(string name)
    {
    }

    public override void MakeShortcut(Shortcut shortcut) => throw new NotSupportedException("macOS has no shortcuts yet.");
}
