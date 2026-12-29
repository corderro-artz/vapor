using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;

namespace Vapor.Machine.Kinds;

/// <summary>Reads what is on the computer and lets the rules decide. It changes nothing.</summary>
public sealed class AppPlanner
{
    private readonly Folders _folders;
    private readonly Records _records;
    private readonly AppFacts _facts;

    internal AppPlanner(Folders folders, Records records, AppFacts facts) => (_folders, _records, _facts) = (folders, records, facts);

    /// <summary>Says what there is to do.</summary>
    public Answer<Outlook> Look(InstallRequest request)
    {
        var entry = _records.Find(request.Source, request.Product.Id);
        // Only a damaged record is mended by installing again.
        if (entry?.Problem is { } problem && problem != Problem.DamagedRecord) return problem;
        var installed = entry?.Product is { } product ? Present(product) : null;
        return InstallRules.Choose(request, installed) switch
        {
            Problem no => no,
            Choice choice => choice switch
            {
                AlreadyInstalled there => new Outlook(there),
                OnDisk => Switch(installed!, SwitchRules.Switch),
                NewApp app => Plan(request, app, installed),
            },
        };
    }

    /// <summary>Says what going back to the version before would do. That needs no catalog.</summary>
    public Answer<Outlook> LookBack(string source, ProductId id)
    {
        if (_records.Find(source, id) is not { } entry) return Problem.NotInstalled;
        if (entry.Problem is { } problem) return problem;
        return Switch(Present(entry.Product!), SwitchRules.RollBack);
    }

    /// <summary>Whether a program of this version is open. vapor's own run ends by itself.</summary>
    public bool IsOpen(InstalledProduct product) => !Itself.Is(product.Source, product.Id)
        && Running.From(_folders.Version(product.Source, product.Id, product.Current.Version));

    /// <summary>A version before that is gone from the disk is no version to go back to.</summary>
    private InstalledProduct Present(InstalledProduct product) => product.Previous is { } previous
        && !Directory.Exists(_folders.Version(product.Source, product.Id, previous.Version.Version))
        ? product with { Previous = null } : product;

    private Answer<Outlook> Switch(InstalledProduct installed, Func<InstalledProduct, InstallFacts, Answer<SwitchPlan>> rule)
    {
        if (installed.Previous is not { } previous) return Problem.NoPrevious;
        return rule(installed, _facts.Gather(installed.FullName, previous.Commands.Keys, previous.Shortcuts.Keys)) switch
        {
            Problem problem => problem,
            SwitchPlan plan => new Outlook(plan),
        };
    }

    private Answer<Outlook> Plan(InstallRequest request, NewApp app, InstalledProduct? installed)
    {
        var facts = _facts.Gather($"{request.Source}/{request.Product.Id}", app.Release.Commands.Keys, app.Release.Shortcuts.Keys);
        return InstallRules.Plan(request, app, facts, installed) switch
        {
            Problem problem => problem,
            InstallPlan plan => new Outlook(plan),
        };
    }
}
