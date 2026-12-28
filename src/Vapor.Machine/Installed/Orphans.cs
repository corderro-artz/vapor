using Vapor.Core.Plans;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Installed;

/// <summary>
/// Commands and shortcuts that vapor made and no record names, as a removal leaves them. One that leads anywhere but
/// into vapor's own programs was made by somebody else and stays, and so does all of a product with a damaged record.
/// </summary>
internal sealed class Orphans(Folders folders, ISystem system, Log log)
{
    internal void Delete(IReadOnlyDictionary<string, Entry> entries, Action<string> reached)
    {
        var products = entries.Values.Select(entry => entry.Product).OfType<InstalledProduct>().ToArray();
        foreach (var command in system.Commands().ToArray())
        {
            if (Owner(command, entries) is null || products.Any(product => product.Commands.ContainsKey(command.Name))) continue;
            Try($"the command {command.Name}", () => system.DeleteCommand(command.Name));
        }
        reached("commands");
        foreach (var shortcut in system.Shortcuts().ToArray())
        {
            if (Owner(shortcut, entries) is not { } owner) continue;
            if (entries.GetValueOrDefault(owner)?.Product?.Shortcuts.ContainsKey(shortcut.Name) == true) continue;
            Try($"the shortcut {shortcut.Name}", () => system.DeleteShortcut(shortcut.Name));
        }
        reached("shortcuts");
    }

    /// <summary>The product it was made for, or null if it has to stay whatever the records say.</summary>
    private string? Owner(Made made, IReadOnlyDictionary<string, Entry> entries) =>
        folders.Owner(made.Program) is { } owner && entries.GetValueOrDefault(owner)?.Problem is null ? owner : null;

    private void Try(string what, Action delete)
    {
        try
        {
            log.Add($"Deleting {what}, which no record names.");
            delete();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Add($"It can't be deleted yet: {error.Message}");
        }
    }
}
