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

    public static Task<Run> RunAtAsync(string catalog, params string[] arguments) =>
        RunAsync(Start(catalog, Path.Combine(Path.GetTempPath(), "vapor-has-nothing-here"), arguments));

    /// <summary>One run with a home of its own, so that nothing of the person's is touched.</summary>
    public static ProcessStartInfo Start(string catalog, string home, params string[] arguments)
    {
        var start = new ProcessStartInfo(Exe, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
        };
        start.Environment["VAPOR_CATALOG"] = catalog;
        start.Environment["VAPOR_HOME"] = home;
        start.Environment["NO_COLOR"] = "1";
        return start;
    }

    public static async Task<Run> RunAsync(ProcessStartInfo start)
    {
        var stop = TestContext.Current.CancellationToken;
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{start.FileName} did not start.");
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync(stop);
        var errors = process.StandardError.ReadToEndAsync(stop);
        await process.WaitForExitAsync(stop);
        return new Run(process.ExitCode, await output, await errors);
    }
}
