using System.Security.Cryptography;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;
using Vapor.Machine.Kinds;

namespace Vapor.Machine.Tests;

/// <summary>A product with one version, and its archive.</summary>
internal sealed record Offer(InstallRequest Request, byte[] Archive)
{
    private static string Platform { get; } =
        OperatingSystem.IsWindows() ? "win-x64" : OperatingSystem.IsMacOS() ? "osx-arm64" : "linux-x64";

    internal static string File(string program) => OperatingSystem.IsWindows() ? program + ".exe" : program;

    internal static Offer Make(string folder, string id, Entry[] extra)
    {
        var archive = System.IO.File.ReadAllBytes(Packer.Zip(folder, [new($"cli/{File("Tool")}", id), new(File("Tool.Desktop")), .. extra]));
        var hash = Sha256.Parse(Convert.ToHexStringLower(SHA256.HashData(archive)))!.Value;
        var release = new AppRelease(SemVersion.Parse("1.0.0")!.Value,
            new Dictionary<string, Download> { [Platform] = new("https://example.com/a.zip", hash, archive.Length, null) },
            new Dictionary<string, SafePath> { ["tool"] = SafePath.Parse("cli/Tool")!.Value },
            new Dictionary<string, SafePath> { ["The tool"] = SafePath.Parse("Tool.Desktop")!.Value }, [SafePath.Parse(".tool")!.Value]);
        var product = new Product(ProductId.Parse(id)!.Value, Kind.App, "Tool", "A tool", "Someone", "MIT", null, null, null, null,
            new Dictionary<SemVersion, string>(), [release]);
        return new(new("vaporsoft", product, null, false, Platform), archive);
    }

    internal HttpClient Serve()
    {
        var server = new PretendServer(Archive);
        for (var i = 0; i < 3; i++) server.Whole();
        return new(server);
    }
}

internal sealed class Unseen : IProgress<StageProgress>
{
    public void Report(StageProgress value)
    {
    }
}
