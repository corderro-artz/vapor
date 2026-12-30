using Vapor.Core;
using Vapor.Core.Safety;
using Vapor.Machine;
using Vapor.Machine.Installed;
using Vapor.Machine.Kinds;
using Vapor.Machine.Sources;

namespace Vapor.Cli;

/// <summary>The options that every command has.</summary>
internal sealed record Shared(bool Json, bool Offline, bool Verbose);

/// <summary>What one run of vapor works with.</summary>
internal sealed class Session(HttpClient http, Computer computer, Log log, string? location, Shared shared)
{
    internal Computer Computer => computer;
    internal Log Log => log;

    /// <summary>What VAPOR_CATALOG says, or null.</summary>
    internal string? Location => location;

    internal bool Json => shared.Json;
    internal bool Offline => shared.Offline;

    /// <summary>A person is there to read a question and to answer it.</summary>
    internal bool CanAsk => !Json && !Console.IsInputRedirected && !Console.IsErrorRedirected;

    internal async Task<Answer<CatalogSnapshot>> CatalogAsync(TimeSpan patience, CancellationToken stop)
    {
        log.Add($"Reading {location ?? Source.DefaultAddress}");
        var source = new Source(http, computer.Folders.Cache, TimeProvider.System);
        var answer = await source.ReadAsync(location, shared.Offline, patience, stop).ConfigureAwait(false);
        // The one line that always brings the newest vapor.
        return answer is Problem problem && problem.Code == Problem.NewerFormat.Code ? problem with { Detail = InstallLine } : answer;
    }

    private static string InstallLine => OperatingSystem.IsWindows()
        ? "irm https://www.vaporsoft.dev/install/vapor.ps1 | iex"
        : "curl -fsSL https://www.vaporsoft.dev/install/vapor.sh | sh";

    internal AppInstaller Installer() => computer.Installer(http, TimeProvider.System, log,
        () => Say("Another vapor is working. Waiting up to a minute."));

    internal SelfSetup Setup() => computer.Setup(TimeProvider.System, log,
        () => Say("Another vapor is working. Waiting up to a minute."));

    internal AppRemover Remover() => computer.Remover(TimeProvider.System, log,
        () => Say("Another vapor is working. Waiting up to a minute."));

    internal static void Say(string line) => Console.Error.WriteLine(SafeText.Display(line));

    internal static string Platform { get; } = FindPlatform();

    private static string FindPlatform()
    {
        var system = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
        var cpu = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture;
        return system + "-" + cpu.ToString().ToLowerInvariant();
    }
}
