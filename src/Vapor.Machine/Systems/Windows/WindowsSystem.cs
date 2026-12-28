using System.Runtime.Versioning;
using System.Text;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Systems.Windows;

/// <summary>
/// Windows lets only some people make symbolic links. So a command is a copy of the launcher with a text file beside it,
/// and a kept folder is a junction.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsSystem(Folders folders, string launcher) : ISystem
{
    public bool CanMakeCommands => File.Exists(launcher);

    public bool CanMakeShortcuts => true;

    public IReadOnlyList<string> Endings { get; } =
        (Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD").Split(';', StringSplitOptions.RemoveEmptyEntries);

    public string CommandPath(string name) => Path.Combine(folders.Commands, name + ".exe");

    public Slot Command(string name)
    {
        if (!Path.Exists(CommandPath(name))) return default;
        var target = TargetOf(name);
        return new(true, File.Exists(target) ? File.ReadAllText(target).Trim() : null);
    }

    public void MakeCommand(string name, string program)
    {
        Directory.CreateDirectory(folders.Commands);
        // The text file comes first, so a launcher without one was never made by vapor.
        File.WriteAllText(TargetOf(name) + ".new", program + "\n", new UTF8Encoding(false));
        File.Move(TargetOf(name) + ".new", TargetOf(name), overwrite: true);
        // A launcher that is there may be running, and rarely changes.
        if (File.Exists(CommandPath(name))) return;
        File.Copy(launcher, CommandPath(name) + ".new", overwrite: true);
        File.Move(CommandPath(name) + ".new", CommandPath(name));
    }

    // vapor's commands are the ones with a text file beside them, also when the launcher itself is already gone.
    public IEnumerable<Made> Commands() => Names(folders.Commands, ".target").Select(name => new Made(name, File.ReadAllText(TargetOf(name)).Trim()));

    public void DeleteCommand(string name)
    {
        // The launcher goes first. The text file says that vapor made it, so it goes last.
        if (File.Exists(CommandPath(name))) Leftovers.DeleteRunning(CommandPath(name));
        File.Delete(TargetOf(name));
    }

    public IEnumerable<Made> Shortcuts() => Names(folders.Shortcuts, ".lnk").Select(name => new Made(name, ShellLink.Read(ShortcutPath(name))));

    public void DeleteShortcut(string name) => File.Delete(ShortcutPath(name));

    private static IEnumerable<string> Names(string folder, string ending) => Directory.Exists(folder)
        ? Directory.EnumerateFiles(folder, "*" + ending).Select(Path.GetFileNameWithoutExtension).OfType<string>() : [];

    public Slot Shortcut(string name)
    {
        var path = ShortcutPath(name);
        return File.Exists(path) ? new(true, ShellLink.Read(path)) : default;
    }

    public void MakeShortcut(Shortcut shortcut)
    {
        Directory.CreateDirectory(folders.Shortcuts);
        var fresh = Leftovers.Fresh(folders.Root) + ".lnk";
        ShellLink.Write(fresh, shortcut);
        File.Move(fresh, ShortcutPath(shortcut.Name), overwrite: true);
    }

    public void MovePins(Shortcut shortcut, Predicate<string> isOld)
    {
        if (!Directory.Exists(folders.Pins)) return;
        foreach (var pin in Directory.EnumerateFiles(folders.Pins, "*.lnk", SearchOption.AllDirectories))
        {
            if (ShellLink.Read(pin) is not { } program || !isOld(program)) continue;
            var fresh = Leftovers.Fresh(folders.Root) + ".lnk";
            ShellLink.Write(fresh, shortcut);
            File.Move(fresh, pin, overwrite: true);
        }
    }

    public void LinkFolder(string link, string target) => Junction.Make(link, target);

    private string TargetOf(string name) => Path.Combine(folders.Commands, name + ".target");

    private string ShortcutPath(string name) => Path.Combine(folders.Shortcuts, name + ".lnk");
}
