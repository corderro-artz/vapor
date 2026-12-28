using System.Diagnostics;

namespace Vapor.EndToEnd;

/// <summary>What one run of vapor gave back.</summary>
internal sealed record Run(int Exit, string Output, string Errors);

/// <summary>The native file. Its path is in <c>VAPOR_EXE</c>; without that, these tests are skipped.</summary>
internal static class VaporProgram
{
    public static async Task<Run> RunAsync(params string[] arguments)
    {
        var path = Environment.GetEnvironmentVariable("VAPOR_EXE");
        Assert.SkipWhen(string.IsNullOrEmpty(path), "Set VAPOR_EXE to the native file to run this. CONTRIBUTING.md says how to build it.");

        var stop = TestContext.Current.CancellationToken;
        var start = new ProcessStartInfo(path, arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{path} did not start.");
        var output = process.StandardOutput.ReadToEndAsync(stop);
        var errors = process.StandardError.ReadToEndAsync(stop);
        await process.WaitForExitAsync(stop);
        return new Run(process.ExitCode, await output, await errors);
    }
}
