using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Kinds;

/// <summary>Copies vapor beside the version there is, which may be running, and then writes its record.</summary>
internal sealed class Placement(Folders folders, Records records, Reconcile reconcile, Log log)
{
    private const string Launcher = "vapor-launcher.exe";

    internal void Place(Self self, SetupPlan vapor)
    {
        var record = vapor.Record;
        var program = folders.Program(record, record.Commands.Values.First());
        if (!File.Exists(program)) Copy(self, record, Path.GetFileName(program));
        foreach (var command in record.Commands.Keys) records.Drop(command, record.FullName);
        records.Write(record);
        log.Add($"Wrote the record of {record.FullName} {record.Current.Version}");
        var problems = reconcile.Finish(record);
        if (problems.Count != 0)
            throw new ProblemException(Problem.Unfinished with { Detail = string.Join('\n', problems.Select(problem => problem.Detail)) });
        reconcile.Clear(record);
    }

    private void Copy(Self self, InstalledProduct record, string name)
    {
        var version = folders.Version(record.Source, record.Id, record.Current.Version);
        var fresh = Leftovers.Fresh(folders.Product(record.Source, record.Id));
        Directory.CreateDirectory(fresh);
        File.Copy(self.Program, Path.Combine(fresh, name));
        // Windows commands are copies of the launcher, which travels with vapor.
        var launcher = Path.Combine(Path.GetDirectoryName(self.Program)!, Launcher);
        if (File.Exists(launcher)) File.Copy(launcher, Path.Combine(fresh, Launcher));
        if (Directory.Exists(version)) Leftovers.PutAside(version);
        Leftovers.Move(fresh, version);
        log.Add($"Copied vapor to {version}");
    }
}
