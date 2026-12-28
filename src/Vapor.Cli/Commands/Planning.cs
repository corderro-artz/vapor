using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Commands;

/// <summary>Finds what the person named and what there is to do for it. It changes nothing.</summary>
internal sealed class Planning(AppPlanner planner, bool prereleases)
{
    internal Outcome Plan(Catalog catalog, string name) => Names.Find(catalog, name) switch
    {
        Problem problem => new(name) { Problem = problem },
        Found found => Plan(new InstallRequest(catalog.Name, found.Product, found.Version, prereleases, Session.Platform)),
    };

    private Outcome Plan(InstallRequest request)
    {
        var outcome = new Outcome($"{request.Source}/{request.Product.Id}") { Request = request };
        return planner.Look(request) switch
        {
            Problem problem => outcome with { Problem = problem },
            Outlook outlook => outlook switch
            {
                InstallPlan plan => outcome with { Plan = plan },
                AlreadyInstalled there => outcome with { There = there },
            },
        };
    }
}
