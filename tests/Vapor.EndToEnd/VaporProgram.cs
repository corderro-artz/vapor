using System.Diagnostics;
using Vapor.Tests;

namespace Vapor.EndToEnd;

/// <summary>What one run of vapor gave back.</summary>
internal sealed record Run(int Exit, string Output, string Errors);

/// <summary>The native file. Its path is in <c>VAPOR_EXE</c>; without that, these tests are skipped.</summary>
internal static class VaporProgram
{
    /// <summary>The Windows launcher, which has to be beside vapor.</summary>
    public static string Launcher => Path.Combine(Path.GetDirectoryName(Exe)!, "vapor-launcher.exe");

    private static string Exe
    {
        get
        {
            var path = Environment.GetEnvironmentVariable("VAPOR_EXE");
            Assert.SkipWhen(string.IsNullOrEmpty(path), "Set VAPOR_EXE to the native file to run this. CONTRIBUTING.md says how to build it.");
            return path!;
        }
    }

    public static Task<Run> RunAsync(params string[] arguments) =>
        RunAtAsync(Repository.PathOf("tests/contract/good"), arguments);

    public static async Task<Run> RunAtAsync(string catalog, params string[] arguments)
    {
        var path = Exe;
        var stop = TestContext.Current.CancellationToken;
        var start = new ProcessStartInfo(path, arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
        start.Environment["VAPOR_CATALOG"] = catalog;
        start.Environment["VAPOR_HOME"] = Path.GetTempPath();
        start.Environment["NO_COLOR"] = "1";
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{path} did not start.");
        var output = process.StandardOutput.ReadToEndAsync(stop);
        var errors = process.StandardError.ReadToEndAsync(stop);
        await process.WaitForExitAsync(stop);
        return new Run(process.ExitCode, await output, await errors);
    }
}
