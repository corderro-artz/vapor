using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine.Kinds;

namespace Vapor.Machine.Tests;

/// <summary>Plans and carries out a change, as the commands do.</summary>
internal static class Carry
{
    internal static async Task Out(AppInstaller installer, AppPlanner planner, InstallRequest request, CancellationToken stop)
    {
        var answer = planner.Look(request);
        var outlook = answer is Outlook found ? found : throw new InvalidOperationException("There is a problem.");
        if (outlook is InstallPlan install)
            await installer.InstallAsync(request, install, new Consent(false, false), new Unseen(), stop);
        else if (outlook is SwitchPlan back)
            await installer.SwitchAsync(back, () => planner.Look(request), new Consent(false, false), stop);
        else throw new InvalidOperationException("There is nothing to do.");
    }

    internal static async Task Back(AppInstaller installer, AppPlanner planner, ProductId id, CancellationToken stop)
    {
        Answer<Outlook> Again() => planner.LookBack("vaporsoft", id);
        var plan = Again() is Outlook outlook && outlook is SwitchPlan back ? back : throw new InvalidOperationException("There is no way back.");
        await installer.SwitchAsync(plan, Again, new Consent(false, false), stop);
    }
}
