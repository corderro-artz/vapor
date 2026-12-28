using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;
using Vapor.Machine.Installed;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Kinds;

/// <summary>The vapor that is running.</summary>
/// <param name="Version">Its version.</param>
/// <param name="Platform">What it was built for.</param>
/// <param name="Program">The full path of its file.</param>
/// <param name="Hash">The download it came from, if the install script said so.</param>
public sealed record Self(SemVersion Version, string Platform, string Program, Sha256 Hash);

/// <param name="Self">The vapor that is running.</param>
/// <param name="Path">Put the folder with the commands on the PATH.</param>
/// <param name="AllowClash">Take the name vapor also when another program has it.</param>
public sealed record SetupRequest(Self Self, bool Path, bool AllowClash);

/// <summary>What there is to do.</summary>
/// <param name="Version">The version of vapor that is in place afterwards.</param>
/// <param name="Vapor">The record to write, if vapor's own changes.</param>
/// <param name="Steps">What differs from the records.</param>
internal sealed record SetupTodo(SemVersion Version, SetupPlan? Vapor, IReadOnlyList<SetupStep> Steps);

/// <summary>Looks at what <c>setup</c> has to do. It changes nothing.</summary>
internal sealed class SetupPlanner(Folders folders, Records records, AppFacts facts, Reconcile reconcile, Checkup checkup, IUserPath path)
{
    private static string FullName => $"{SetupRules.Source}/{SetupRules.Vapor}";

    internal Answer<SetupTodo> Plan(SetupRequest request)
    {
        var installed = records.Find(SetupRules.Source, SetupRules.Vapor)?.Product;
        var isNew = installed is null || IsDownload(request.Self, installed);
        var isTaking = !isNew && request.AllowClash && !installed!.Commands.ContainsKey(SetupRules.Vapor.ToString());
        if (!isNew && !isTaking) return new SetupTodo(installed!.Current.Version, null, [.. Steps(request, null, false)]);
        var version = isNew ? new(request.Self.Version, request.Self.Hash, request.Self.Platform) : installed!.Current;
        return SetupRules.Place(version, Facts(request.Self), installed, request.AllowClash) switch
        {
            Problem problem => problem,
            SetupPlan plan => new SetupTodo(plan.Record.Current.Version, plan, [.. Steps(request, plan, isNew)]),
        };
    }

    /// <summary>A vapor from outside its own folder, with another version than the one in place, or with that one gone.</summary>
    private bool IsDownload(Self self, InstalledProduct installed) => folders.Owner(self.Program) != FullName
        && (installed.Current.Version != self.Version
            || !File.Exists(folders.Program(installed, SafePath.Parse(SetupRules.Vapor.ToString())!.Value)));

    /// <summary>The download itself may be on the PATH, and is not another program.</summary>
    private InstallFacts Facts(Self self)
    {
        var found = facts.Gather(FullName, [SetupRules.Vapor.ToString(), SetupRules.Source], []);
        return found with
        {
            Commands = [.. found.Commands.Select(command => Folders.AreSame(command.Other?.File, self.Program) ? command with { Other = null } : command)],
        };
    }

    private IEnumerable<SetupStep> Steps(SetupRequest request, SetupPlan? vapor, bool isNew)
    {
        if (isNew) yield return new(SetupWork.Place, vapor!.Record.Current.Version.ToString());
        foreach (var left in reconcile.Left()) yield return new(SetupWork.Clear, left);
        var products = records.All().Select(entry => entry.Product).OfType<InstalledProduct>()
            .Where(product => vapor is null || product.FullName != FullName);
        foreach (var product in vapor is null ? products : products.Append(vapor.Record))
        {
            foreach (var step in checkup.Of(product)) yield return step;
        }
        if (request.Path && !path.Has()) yield return new(SetupWork.Path, folders.Commands);
    }
}
