using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine;

namespace Vapor.Cli.Commands;

/// <summary>Finds what the person named and what there is to do for it. It changes nothing.</summary>
internal sealed class Planning(Computer computer, bool prereleases)
{
    internal Outcome Plan(Catalog catalog, string name) => Names.Find(catalog, name) switch
    {
        Problem problem => new(name) { Problem = problem },
        Found found => Plan(Request(catalog, found), new($"{catalog.Name}/{found.Product.Id}")
        {
            Before = computer.Records.Find(catalog.Name, found.Product.Id)?.Product,
        }),
    };

    private InstallRequest Request(Catalog catalog, Found found) =>
        new(catalog.Name, found.Product, found.Version, prereleases, Session.Platform);

    /// <summary>Adds to what is known about a product what there is to do for it.</summary>
    internal Outcome Plan(InstallRequest request, Outcome known)
    {
        var outcome = known with { Request = request, Again = () => computer.Planner.Look(request) };
        return computer.Planner.Look(request) switch
        {
            Problem problem => outcome with { Problem = problem },
            Outlook outlook => With(outcome, outlook),
        };
    }

    /// <summary>Going back to a version that was pulled is asked about.</summary>
    internal static Outcome Warn(Outcome outcome, Catalog? catalog)
    {
        var record = outcome.Plan!.Record;
        var product = catalog?.Name == record.Source ? catalog.Products.FirstOrDefault(product => product.Id == record.Id) : null;
        return product?.Pulled.TryGetValue(record.Current.Version, out var reason) == true
            ? outcome with { Question = $"{record.Id} {record.Current.Version} was pulled: {reason}. Go back to it anyway?" }
            : outcome;
    }

    internal static Outcome With(Outcome outcome, Outlook outlook) => outlook switch
    {
        InstallPlan plan => outcome with { Plan = plan },
        SwitchPlan plan => outcome with { Plan = plan },
        AlreadyInstalled there => outcome with { There = there },
    };
}
