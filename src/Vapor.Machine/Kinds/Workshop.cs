using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Machine.Installed;
using Vapor.Machine.Systems;
using Vapor.Machine.Unpacking;

namespace Vapor.Machine.Kinds;

/// <summary>Turns a checked download into the folder of a version. If that fails, nothing of it is left.</summary>
internal sealed class Workshop(Folders folders, ISystem system, Log log)
{
    internal void Build(InstallPlan plan, string archive, IProgress<StageProgress> progress, Action<string> reached, CancellationToken stop)
    {
        var product = plan.Record;
        var version = folders.Version(product.Source, product.Id, product.Current.Version);
        var fresh = Leftovers.Fresh(folders.Product(product.Source, product.Id));
        try
        {
            log.Add($"Unpacking to {fresh}");
            Unpack(plan, archive, fresh, progress, stop);
            reached("unpack");
            foreach (var keep in product.Keep) Link(product, keep, fresh);
            reached("link");
            stop.ThrowIfCancellationRequested();
            if (Directory.Exists(version)) PutAside(version);
            Leftovers.Move(fresh, version);
            log.Add($"Moved it to {version}");
            reached("rename");
        }
        catch (Exception error) when (error is ProblemException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            Leftovers.Delete(fresh);
            throw;
        }
    }

    private static void Unpack(InstallPlan plan, string archive, string fresh, IProgress<StageProgress> progress, CancellationToken stop)
    {
        var platform = plan.Record.Current.Platform;
        progress.Report(new(Stage.Unpack));
        var files = Unpacker.Unpack(archive, fresh, new(plan.Download.Folder?.ToString(), [.. AppContents.Programs(plan.Release, platform)]),
            new(), new StageBytes(Stage.Unpack, null, progress), stop);
        if (AppContents.Check(plan.Release, platform, files) is { } problem) throw new ProblemException(problem);
    }

    private void Link(InstalledProduct product, SafePath keep, string fresh)
    {
        var kept = folders.Kept(product.Source, product.Id, keep);
        var link = Path.GetFullPath(Path.Combine(fresh, keep.ToString()));
        Directory.CreateDirectory(kept);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        log.Add($"Linking {keep} to {kept}");
        system.LinkFolder(link, kept);
    }

    /// <summary>The folder of a version whose record was damaged is still there.</summary>
    private static void PutAside(string version)
    {
        try
        {
            Leftovers.PutAside(version);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ProblemException(Problem.InUse, error);
        }
    }
}
