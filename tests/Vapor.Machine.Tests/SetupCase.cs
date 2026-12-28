using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Versions;
using Vapor.Machine.Installed;
using Vapor.Machine.Kinds;

namespace Vapor.Machine.Tests;

/// <summary>A downloaded vapor, and an empty home for it.</summary>
public abstract class SetupCase : InstallCase
{
    private protected static readonly ProductId s_vapor = SetupRules.Vapor;
    private protected static readonly string s_platform = OperatingSystem.IsWindows() ? "win-x64" : "linux-x64";

    private protected Self Download(string version = "1.0.0", string content = "vapor")
    {
        var folder = NewFolder();
        var program = Path.Combine(folder, Program("vapor"));
        File.WriteAllText(program, content + version);
        File.WriteAllText(Path.Combine(folder, "vapor-launcher.exe"), "launcher");
        return new(SemVersion.Parse(version)!.Value, s_platform, program, Sha256.Unknown);
    }

    private protected SelfSetup Setup() => Computer.Setup(TimeProvider.System, new(Folders.Logs, TimeProvider.System), () => { });

    private protected static SetupRequest Request(Self self) => new(self, false, false);

    private protected Task<SetupReport> Run(Self self) => Setup().RunAsync(Request(self), Stop);

    private protected IReadOnlyList<SetupStep> Look(Self self) =>
        Setup().Look(Request(self)) is SetupReport report ? report.Steps : throw new InvalidOperationException("No report.");

    private protected InstalledProduct Record => Computer.Records.Find("vaporsoft", s_vapor)!.Product!;
}
