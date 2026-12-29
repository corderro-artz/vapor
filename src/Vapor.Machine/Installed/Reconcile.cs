using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Installed;

/// <summary>
/// Compares the records with the disk and mends the difference. It runs under the lock, before anything is changed,
/// so an install that was stopped anywhere needs no diary of its steps.
/// </summary>
internal sealed class Reconcile(Folders folders, Records records, ISystem system, Log log)
{
    private readonly Links _links = new(folders, system, log);

    /// <param name="reached">For the tests, which stop in the middle of a removal.</param>
    internal void Run(Action<string>? reached = null)
    {
        foreach (var file in Directory.EnumerateFiles(folders.Root).Where(Leftovers.Is)) File.Delete(file);
        var entries = records.All().ToDictionary(entry => entry.FullName, StringComparer.Ordinal);
        // Commands and shortcuts go before the folders, so that none leads to a folder that is gone.
        new Orphans(folders, system, log).Delete(entries, reached ?? (_ => { }));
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

    /// <summary>What <see cref="Run"/> would delete. It changes nothing.</summary>
    internal IEnumerable<string> Left()
    {
        if (!Directory.Exists(folders.Root)) return [];
        var entries = records.All().ToDictionary(entry => entry.FullName, StringComparer.Ordinal);
        var versions = !Directory.Exists(folders.Apps) ? [] :
            from product in Directory.EnumerateDirectories(folders.Apps).SelectMany(Directory.EnumerateDirectories)
            let entry = entries.GetValueOrDefault($"{Path.GetFileName(Path.GetDirectoryName(product))}/{Path.GetFileName(product)}")
            from version in Directory.EnumerateDirectories(product)
            where IsLeft(version, entry) && !Running.From(version)
            select version;
        return [.. Directory.EnumerateFiles(folders.Root).Where(Leftovers.Is), .. new Orphans(folders, system, log).Find(entries), .. versions];
    }

    private static bool IsLeft(string version, Entry? entry) =>
        Leftovers.Is(version) || (entry?.Problem is null && !IsNamed(Path.GetFileName(version), entry?.Product));

    /// <summary>
    /// Deletes the versions that no record names, once no program runs from them. A product whose record can't be
    /// read keeps all of them.
    /// </summary>
    private void Clear(string folder, Entry? entry)
    {
        foreach (var version in Directory.GetDirectories(folder).Where(version => IsLeft(version, entry))) Remove(version);
        if (!Directory.EnumerateFileSystemEntries(folder).Any()) Leftovers.Delete(folder);
    }

    private static bool IsNamed(string version, InstalledProduct? product) => product is not null
        && (version == product.Current.Version.ToString() || version == product.Previous?.Version.Version.ToString());

    /// <summary>After a change of version, only that one and the one before stay.</summary>
    internal void Clear(InstalledProduct product) =>
        Clear(folders.Product(product.Source, product.Id), new(product.Source, product.Id, product));

    private void Remove(string version)
    {
        try
        {
            if (Running.From(version))
            {
                log.Add($"A program runs from {version}, so it stays for now.");
                return;
            }
            log.Add($"Deleting {version}, which no record names.");
            Leftovers.Delete(Leftovers.Is(version) ? version : Leftovers.PutAside(version));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Add($"It is in use: {error.Message}");
        }
    }

    /// <summary>Makes what a record names. See <see cref="Links.Finish"/>.</summary>
    internal IReadOnlyList<Problem> Finish(InstalledProduct product, Action<string>? reached = null) => _links.Finish(product, reached);
}
