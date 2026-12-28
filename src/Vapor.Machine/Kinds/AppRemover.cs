using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Kinds;

/// <param name="Path">Where a product's kept folders are.</param>
/// <param name="Size">The bytes of the files in them.</param>
public sealed record KeptFolder(string Path, long Size);

/// <summary>What there is of one product to remove.</summary>
/// <param name="Installed">Null when it isn't installed.</param>
/// <param name="Kept">Null when it keeps nothing.</param>
public sealed record Removable(InstalledProduct? Installed, KeptFolder? Kept);

/// <summary>Removes an app. Its record goes first, and from then on it isn't installed. The rest is cleared away.</summary>
public sealed class AppRemover
{
    private static readonly EnumerationOptions s_everyFile = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
    private readonly Folders _folders;
    private readonly Records _records;
    private readonly Reconcile _reconcile;
    private readonly Func<CancellationToken, Task<IDisposable>> _lock;
    private readonly Log _log;
    private readonly Itself _itself;

    internal AppRemover(Folders folders, Records records, Reconcile reconcile, Itself itself,
        Func<CancellationToken, Task<IDisposable>> takeLock, Log log) =>
        (_folders, _records, _reconcile, _itself, _lock, _log) = (folders, records, reconcile, itself, takeLock, log);

    /// <summary>For the tests, which stop here as a power cut would.</summary>
    internal Action<string> Reached { get; init; } = _ => { };

    /// <summary>
    /// Every product that is installed, left something behind or was being removed when vapor stopped, as
    /// source/product.
    /// </summary>
    public IReadOnlyList<string> Known() => [.. _records.All().Select(entry => entry.FullName)
        .Concat(Within(_folders.Apps)).Concat(Within(_folders.Keep)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    private static IEnumerable<string> Within(string root) => !Directory.Exists(root) ? [] :
        from source in Directory.EnumerateDirectories(root)
        from product in Directory.EnumerateDirectories(source)
        where ProductId.Parse(Path.GetFileName(source)) is not null && ProductId.Parse(Path.GetFileName(product)) is not null
        select $"{Path.GetFileName(source)}/{Path.GetFileName(product)}";

    /// <summary>Every installed product but vapor itself, which can only go after them.</summary>
    public IReadOnlyList<string> Others() => _itself.Others();

    /// <summary>Why vapor stays for now.</summary>
    public static Problem StillThere(IEnumerable<string> others) => Itself.StillThere(others);

    /// <summary>Says what there is, and why it can't go now. It changes nothing.</summary>
    public Answer<Removable> Look(string source, ProductId id)
    {
        var entry = _records.Find(source, id);
        if (entry?.Problem is { } problem) return problem;
        // Also without a record: a stopped removal can leave the folder of a program that is open.
        var folder = _folders.Product(source, id);
        if (Directory.Exists(folder) && Running.From(folder, exceptMe: Itself.Is(source, id))) return Problem.InUse;
        return new Removable(entry?.Product, Kept(source, id));
    }

    /// <param name="source">The catalog it came from.</param>
    /// <param name="id">The product.</param>
    /// <param name="purge">The kept folders go too.</param>
    /// <param name="stop">Stops before anything is changed.</param>
    /// <returns>What was there.</returns>
    public async Task<Removable> RemoveAsync(string source, ProductId id, bool purge, CancellationToken stop)
    {
        _log.Keep();
        try
        {
            using var held = await _lock(stop).ConfigureAwait(false);
            _reconcile.Run();
            Reached("lock");
            var there = Look(source, id) switch
            {
                Removable removable => removable,
                Problem problem => throw new ProblemException(problem),
            };
            stop.ThrowIfCancellationRequested();
            _itself.GoesLast(source, id);
            if (there.Installed is not null) Forget(source, id);
            _itself.Leave(source, id);
            if (purge && there.Kept is { } kept) Purge(kept);
            return there;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ProblemException(Problem.Disk with { Detail = error.Message }, error);
        }
    }

    private void Forget(string source, ProductId id)
    {
        _records.Delete(source, id);
        _log.Add($"Removed the record of {source}/{id}");
        Reached("record");
        _reconcile.Run(Reached);
    }

    private void Purge(KeptFolder kept)
    {
        _log.Add($"Deleting {kept.Path}");
        try
        {
            Directory.Delete(kept.Path, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ProblemException(Problem.PurgeFailed with { Detail = error.Message }, error);
        }
    }

    private KeptFolder? Kept(string source, ProductId id)
    {
        var folder = _folders.KeptBy(source, id);
        if (!Directory.Exists(folder)) return null;
        return new(folder, new DirectoryInfo(folder).EnumerateFiles("*", s_everyFile).Sum(file => file.Length));
    }
}
