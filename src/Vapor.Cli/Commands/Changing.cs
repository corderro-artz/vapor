using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Commands;

/// <param name="AllowClash">A command that something else has is taken without asking.</param>
/// <param name="Yes">Every other question is answered with yes.</param>
internal sealed record Allowed(bool AllowClash, bool Yes);

/// <summary>Carries out what was planned. Every question comes before the first change, and each product is done on its own.</summary>
internal sealed class Changing(Session session, Allowed allowed, InstallScreen screen)
{
    internal async Task CarryOutAsync(List<Outcome> outcomes, CancellationToken stop)
    {
        for (var i = 0; i < outcomes.Count; i++)
            outcomes[i] = Question.Settle(outcomes[i], session.CanAsk, allowed.AllowClash, allowed.Yes);
        var installer = session.Installer();
        for (var i = 0; i < outcomes.Count; i++)
        {
            if (outcomes[i].Problem is null) outcomes[i] = await DoAsync(installer, outcomes[i], stop).ConfigureAwait(false);
        }
    }

    private async Task<Outcome> DoAsync(AppInstaller installer, Outcome outcome, CancellationToken stop)
    {
        var consent = new Consent(allowed.AllowClash, session.Offline);
        try
        {
            // What is installed already gets back what is missing of it.
            if (outcome.There is { } there) await installer.MendAsync(there.Installed, stop).ConfigureAwait(false);
            if (outcome.Plan is SwitchPlan back) await installer.SwitchAsync(back, outcome.Again!, consent, stop).ConfigureAwait(false);
            else if (outcome.Plan is InstallPlan install) await InstallAsync(installer, outcome.Request!, install, consent, stop).ConfigureAwait(false);
            else return outcome;
            var isOpen = outcome.Before is { } before && session.Computer.Planner.IsOpen(before);
            return outcome with { IsDone = true, IsOpen = isOpen };
        }
        // The one place where a problem from deep inside comes out.
        catch (ProblemException error)
        {
            session.Log.Add(error);
            return outcome with { Problem = error.Problem };
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return outcome with { Problem = Problem.Stopped };
        }
    }

    private async Task InstallAsync(AppInstaller installer, InstallRequest request, InstallPlan plan, Consent consent, CancellationToken stop)
    {
        using var progress = screen.Start(plan);
        await installer.InstallAsync(request, plan, consent, progress, stop).ConfigureAwait(false);
        progress.Complete();
    }
}
