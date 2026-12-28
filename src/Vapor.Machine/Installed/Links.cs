using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Machine.Downloads;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Installed;

/// <summary>Makes what a record names: the commands and shortcuts, and pinned copies of those.</summary>
internal sealed class Links(Folders folders, ISystem system, Log log)
{
    /// <summary>
    /// Makes what the record names and isn't there, moves what follows the version, and deletes the download.
    /// </summary>
    /// <param name="product">The record.</param>
    /// <param name="reached">For the tests, which stop in the middle of a change.</param>
    internal IReadOnlyList<Problem> Finish(InstalledProduct product, Action<string>? reached = null)
    {
        var problems = new List<Problem>();
        foreach (var (name, path) in product.Commands) Try(() => Command(name, folders.Program(product, path)), problems);
        Retire(product, "command", product.Previous?.Commands, product.Commands, system.Command, system.DeleteCommand, problems);
        reached?.Invoke("commands");
        foreach (var (name, path) in product.Shortcuts)
            Try(() => Shortcut(product, new(name, folders.Program(product, path), product.ShortcutId(name))), problems);
        Retire(product, "shortcut", product.Previous?.Shortcuts, product.Shortcuts, system.Shortcut, system.DeleteShortcut, problems);
        reached?.Invoke("shortcuts");
        Try(() =>
        {
            new Part(folders.Cache, product.Current.Hash).Delete();
            return null;
        }, []);
        return problems;
    }

    /// <summary>Deletes what the version before had and this one hasn't, if it still leads to that version.</summary>
    private void Retire(InstalledProduct product, string what, IReadOnlyDictionary<string, SafePath>? before,
        IReadOnlyDictionary<string, SafePath> now, Func<string, Slot> look, Action<string> delete, List<Problem> problems)
    {
        foreach (var (name, path) in before?.Where(item => !now.ContainsKey(item.Key)) ?? [])
        {
            Try(() =>
            {
                if (!Folders.AreSame(look(name).Program, folders.Program(product, product.Previous!.Version, path))) return null;
                log.Add($"Deleting the {what} {name}, which {product.Current.Version} doesn't have.");
                delete(name);
                return null;
            }, problems);
        }
    }

    private static void Try(Func<Problem?> work, List<Problem> problems)
    {
        try
        {
            if (work() is { } problem) problems.Add(problem);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            problems.Add(Problem.Disk with { Detail = error.Message });
        }
    }

    private Problem? Command(string name, string program)
    {
        var there = system.Command(name);
        if (Folders.AreSame(there.Program, program)) return null;
        if (there.Exists && folders.Owner(there.Program) is null) return Problem.CommandInTheWay with { Detail = system.CommandPath(name) };
        if (!system.CanMakeCommands) return Problem.NoLauncher;
        log.Add($"Making the command {name} for {program}");
        system.MakeCommand(name, program);
        return null;
    }

    private Problem? Shortcut(InstalledProduct product, Shortcut shortcut)
    {
        var there = system.Shortcut(shortcut.Name);
        // One that somebody else put there since stays as it is.
        var isTheirs = there.Exists && folders.Owner(there.Program) != product.FullName;
        if (!isTheirs && !Folders.AreSame(there.Program, shortcut.Program))
        {
            log.Add($"Making the shortcut {shortcut.Name} for {shortcut.Program}");
            system.MakeShortcut(shortcut);
        }
        system.MovePins(shortcut, program => IsEarlier(product, shortcut, program));
        return null;
    }

    /// <summary>The same program in another version of the product, as a pinned copy of the shortcut may still name it.</summary>
    private bool IsEarlier(InstalledProduct product, Shortcut shortcut, string program)
    {
        if (folders.Owner(program) != product.FullName || Folders.AreSame(program, shortcut.Program)) return false;
        var inside = Inside(product, program);
        return Folders.AreSame(inside, Inside(product, shortcut.Program))
            || (product.Previous is { } previous && previous.Shortcuts.TryGetValue(shortcut.Name, out var path)
                && Folders.AreSame(inside, Inside(product, folders.Program(product, previous.Version, path))));
    }

    /// <summary>A program's path inside its version folder.</summary>
    private string Inside(InstalledProduct product, string program)
    {
        var path = Path.GetRelativePath(folders.Product(product.Source, product.Id), program);
        return path[(path.IndexOf(Path.DirectorySeparatorChar, StringComparison.Ordinal) + 1)..];
    }
}
