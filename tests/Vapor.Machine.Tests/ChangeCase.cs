using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;
using Vapor.Machine.Kinds;

namespace Vapor.Machine.Tests;

/// <summary>What the tests of upgrades and rollbacks share.</summary>
public abstract class ChangeCase : InstallCase
{
    private protected string Settings => Path.Combine(Kept, "settings");

    private protected InstalledProduct Record => Assert.Single(Computer.Records.All(), entry => entry.Id.ToString() == "tool").Product!;

    private protected Offer Version(string version, string command = "tool") =>
        Offer.Make(NewFolder(), "tool", [], version, command);

    private protected Outlook Outlook(InstallRequest request) =>
        Look(request) is Outlook outlook ? outlook : throw new InvalidOperationException("There is a problem.");

    /// <summary>As vapor upgrade does: by name, or with everything else.</summary>
    private protected Task Upgrade(Offer offer, Action<string>? reached = null, Goal goal = Goal.Upgrade) =>
        Change(offer, offer.Request with { Goal = goal }, reached);

    private protected Task Change(Offer offer, InstallRequest request, Action<string>? reached = null) =>
        Carry.Out(Installer(offer, reached), Computer.Planner, request, Stop);

    private protected Task RollBack(Offer offer, Action<string>? reached = null) =>
        Carry.Back(Installer(offer, reached), Computer.Planner, offer.Request.Product.Id, Stop);

    private protected async Task<(Offer One, Offer Two)> Installed()
    {
        var one = Version("1.0.0");
        await Install(one);
        File.WriteAllText(Settings, "mine");
        return (one, Version("2.0.0").After(one));
    }

    private protected Task Mend(Offer offer) => Installer(offer).MendAsync(Record, Stop);

    private protected IEnumerable<string?> Versions() =>
        Directory.GetDirectories(Path.GetDirectoryName(VersionFolder())!).Select(Path.GetFileName).Order();

    /// <summary>The record, the command and the shortcut all say the same version.</summary>
    private protected void Is(string version, string? before) =>
        Vapor.Machine.Tests.Installed.Is(Computer, Record, VersionFolder(version: version), version, before);

    private protected static Action<string> Cut(string step) => reached =>
    {
        if (reached == step) throw new PowerCut();
    };

    private protected sealed class PowerCut : Exception;
}
