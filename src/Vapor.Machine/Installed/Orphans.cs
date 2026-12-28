using Vapor.Core.Plans;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Installed;

/// <summary>
/// Commands and shortcuts of a product that has no record, as a removal leaves them. One that leads anywhere but into
/// vapor's own programs was made by somebody else. One into a product that is installed stays too, because it may be
/// the person's own, and so does all of a product with a damaged record.
/// </summary>
internal sealed class Orphans(Folders folders, ISystem system, Log log)
{
    internal void Delete(IReadOnlyDictionary<string, Entry> entries, Action<string> reached)
    {
        var products = entries.Values.Select(entry => entry.Product).OfType<InstalledProduct>().ToArray();
        foreach (var command in system.Commands().Where(command => IsLeft(command, entries)).ToArray())
        {
            if (products.Any(product => product.Commands.ContainsKey(command.Name))) continue;
            Try($"the command {command.Name}", () => system.DeleteCommand(command.Name));
        }
        reached("commands");
        foreach (var shortcut in system.Shortcuts().Where(shortcut => IsLeft(shortcut, entries)).ToArray())
            Try($"the shortcut {shortcut.Name}", () => system.DeleteShortcut(shortcut.Name));
        reached("shortcuts");
    }

    /// <summary>The names of the commands and shortcuts that <see cref="Delete"/> would take.</summary>
    internal IEnumerable<string> Find(IReadOnlyDictionary<string, Entry> entries) =>
        system.Commands().Concat(system.Shortcuts()).Where(made => IsLeft(made, entries)).Select(made => made.Name);

    /// <summary>It leads into a product of vapor's that has no record.</summary>
    private bool IsLeft(Made made, IReadOnlyDictionary<string, Entry> entries) =>
        folders.Owner(made.Program) is { } owner && !entries.ContainsKey(owner);

    private void Try(string what, Action delete)
    {
        try
        {
            log.Add($"Deleting {what}, whose product isn't installed.");
            delete();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Add($"It can't be deleted yet: {error.Message}");
        }
    }
}
