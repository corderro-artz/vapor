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

    internal Task<Answer<CatalogSnapshot>> CatalogAsync(TimeSpan patience, CancellationToken stop)
    {
        log.Add($"Reading {location ?? Source.DefaultAddress}");
        return new Source(http, computer.Folders.Cache, TimeProvider.System).ReadAsync(location, shared.Offline, patience, stop);
    }

    internal AppInstaller Installer() => computer.Installer(http, TimeProvider.System, log,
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
