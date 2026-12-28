using Vapor.Core.Plans;
using Vapor.Machine.Installed;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Kinds;

/// <summary>Looks at everything on the computer that an app could run into. It changes nothing.</summary>
internal sealed class AppFacts(Folders folders, Records records, ISystem system, SearchPath path)
{
    /// <param name="product">The product, as source/product.</param>
    /// <param name="commands">The commands the version wants.</param>
    /// <param name="shortcuts">The shortcuts it wants.</param>
    internal InstallFacts Gather(string product, IEnumerable<string> commands, IEnumerable<string> shortcuts)
    {
        var others = records.All().Where(entry => entry.FullName != product).ToArray();
        return new([.. commands.Select(name => Command(name, product, others))],
            system.CanMakeShortcuts ? [.. shortcuts.Where(name => IsTaken(name, product, others))] : [],
            FreeBytes(), system.CanMakeCommands, system.CanMakeShortcuts);
    }

    private CommandFacts Command(string name, string product, Entry[] others)
    {
        var there = system.Command(name);
        var owner = folders.Owner(there.Program);
        // A command that no record names any more is free. A record that can't be read might name it.
        var holder = others.FirstOrDefault(entry => entry.Product?.Commands.ContainsKey(name) ?? entry.FullName == owner);
        return new(name, holder?.FullName, there.Exists && owner is null, path.Find(name));
    }

    private bool IsTaken(string name, string product, Entry[] others)
    {
        var there = system.Shortcut(name);
        return (there.Exists && folders.Owner(there.Program) != product)
            || others.Any(entry => entry.Product?.Shortcuts.ContainsKey(name) == true);
    }

    private long? FreeBytes()
    {
        var folder = folders.Root;
        while (!Directory.Exists(folder)) folder = Path.GetDirectoryName(folder)!;
        try
        {
            return new DriveInfo(folder).AvailableFreeSpace;
        }
        // A folder on another computer has no drive to ask.
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }
}
