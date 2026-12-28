using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;
using Vapor.Machine.Kinds;

namespace Vapor.Machine.Tests;

/// <summary>An app in an archive, a server that has it, and an empty home for vapor.</summary>
public abstract class InstallCase : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("vapor test ");
    private readonly List<HttpClient> _clients = [];

    protected InstallCase()
    {
        Folders = Folders.Under(Path.Combine(_root.FullName, "home"));
        Launcher = Path.Combine(_root.FullName, "vapor-launcher.exe");
        File.WriteAllText(Launcher, "launcher");
        Computer = new(Folders, Launcher, "");
    }

    protected Folders Folders { get; }

    protected string Launcher { get; }

    protected Computer Computer { get; }

    protected static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        foreach (var client in _clients) client.Dispose();
        _root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }

    protected static string Program(string name) => Offer.File(name);

    protected string VersionFolder(string id = "tool", string version = "1.0.0") =>
        Path.Combine(Folders.Root, "apps", "vaporsoft", id, version);

    protected string Kept => Path.Combine(Folders.Root, "keep", "vaporsoft", "tool", ".tool");

    /// <summary>An empty folder that is deleted with the rest.</summary>
    private protected string NewFolder() => _root.CreateSubdirectory(Path.GetRandomFileName()).FullName;

    private protected Offer Make(string id = "tool", params Entry[] extra) =>
        Offer.Make(NewFolder(), id, extra);

    protected Answer<Outlook> Look(InstallRequest request) => Computer.Planner.Look(request);

    protected InstallPlan Plan(InstallRequest request) =>
        Look(request) is Outlook outlook && outlook is InstallPlan plan ? plan : throw new InvalidOperationException("There is no plan.");

    private protected AppInstaller Installer(Offer offer, Action<string>? reached = null)
    {
        var client = offer.Serve();
        _clients.Add(client);
        return Computer.Installer(client, new NoWaiting(), new Log(Folders.Logs, TimeProvider.System), () => { }, reached ?? (_ => { }));
    }

    private protected async Task Install(Offer offer, Action<string>? reached = null, bool allowClash = false, CancellationToken? stop = null) =>
        await Installer(offer, reached).InstallAsync(offer.Request, Plan(offer.Request), new Consent(allowClash, false), new Unseen(), stop ?? Stop);

    private protected Task CarryOut(Offer offer, InstallPlan plan) =>
        Installer(offer).InstallAsync(offer.Request, plan, new Consent(false, false), new Unseen(), Stop);

    protected void IsInstalled(string id = "tool") => Installed.IsComplete(Computer, id, VersionFolder(id));

    private protected AppRemover Remover(Action<string>? reached = null) =>
        Computer.Remover(TimeProvider.System, new Log(Folders.Logs, TimeProvider.System), () => { }, reached ?? (_ => { }));
}
