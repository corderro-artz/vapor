using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Downloads;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Installed;

/// <summary>
/// Compares the records with the disk and mends the difference. It runs under the lock, before anything is changed,
/// so an install that was stopped anywhere needs no diary of its steps.
/// </summary>
internal sealed class Reconcile(Folders folders, Records records, ISystem system, Log log)
{
    internal void Run()
    {
        foreach (var file in Directory.EnumerateFiles(folders.Root).Where(Leftovers.Is)) File.Delete(file);
        var entries = records.All().ToDictionary(entry => entry.FullName, StringComparer.Ordinal);
        if (Directory.Exists(folders.Apps))
        {
            foreach (var product in Directory.EnumerateDirectories(folders.Apps).SelectMany(Directory.EnumerateDirectories))
                Clear(product, entries.GetValueOrDefault($"{Path.GetFileName(Path.GetDirectoryName(product))}/{Path.GetFileName(product)}"));
        }
        foreach (var product in entries.Values.Select(entry => entry.Product).OfType<InstalledProduct>())
        {
            foreach (var problem in Finish(product)) log.Add($"{product.FullName}: {problem.Message} {problem.Detail}");
        }
    }

    /// <summary>Deletes the versions that no record names. A product whose record can't be read keeps all of them.</summary>
    private void Clear(string folder, Entry? entry)
    {
        foreach (var version in Directory.GetDirectories(folder))
        {
            if (Leftovers.Is(version)) Leftovers.Delete(version);
            else if (entry?.Problem is null && !IsNamed(Path.GetFileName(version), entry?.Product)) Remove(version);
        }
    }

    private static bool IsNamed(string version, InstalledProduct? product) => product is not null
        && (version == product.Current.Version.ToString() || version == product.Previous?.Version.ToString());

    private void Remove(string version)
    {
        try
        {
            log.Add($"Deleting {version}, which no record names.");
            Leftovers.Delete(Leftovers.PutAside(version));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Add($"It is in use: {error.Message}");
        }
    }

    /// <summary>Makes what the record names and isn't there, and deletes the download.</summary>
    internal IReadOnlyList<Problem> Finish(InstalledProduct product)
    {
        var problems = new List<Problem>();
        foreach (var (name, path) in product.Commands) Try(() => Command(name, folders.Program(product, path)), problems);
        foreach (var (name, path) in product.Shortcuts)
            Try(() => Shortcut(product, new(name, folders.Program(product, path), product.ShortcutId(name))), problems);
        Try(() =>
        {
            new Part(folders.Cache, product.Current.Hash).Delete();
            return null;
        }, []);
        return problems;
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
        if (Folders.AreSame(there.Program, shortcut.Program) || (there.Exists && folders.Owner(there.Program) != product.FullName)) return null;
        log.Add($"Making the shortcut {shortcut.Name} for {shortcut.Program}");
        system.MakeShortcut(shortcut);
        return null;
    }
}
