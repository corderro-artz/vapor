using System.Reflection;
using System.Runtime.InteropServices;
using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Versions;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Commands;

/// <summary>The vapor that is running.</summary>
internal static class Myself
{
    internal static string Version =>
        typeof(Myself).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    /// <param name="sha256">What the install script says about its download.</param>
    internal static Answer<Self> Find(string? sha256)
    {
        var program = Environment.ProcessPath!;
        // A vapor with its parts beside it isn't one file that can be copied.
        if (File.Exists(Path.ChangeExtension(program, ".dll"))) return Problem.NotNative;
        var hash = sha256 is null ? Sha256.Unknown : Sha256.Parse(sha256.ToLowerInvariant());
        if (hash is not { } known) return Problem.WrongUse with { Detail = "--sha256 takes the 64 characters of a SHA-256." };
        var system = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
        var processor = RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
        return new Self(SemVersion.Parse(Version)!.Value, $"{system}-{processor}", program, known);
    }
}
