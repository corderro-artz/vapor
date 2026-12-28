using System.Diagnostics;

namespace Vapor.Machine.Tests;

/// <summary>The stand-in, copied into a folder and left waiting there, as a product is while a person has it open.</summary>
internal sealed class RunningProgram : IDisposable
{
    private readonly Process _process;

    private RunningProgram(Process process) => _process = process;

    internal static RunningProgram In(string folder)
    {
        Directory.CreateDirectory(folder);
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "StandIn*"))
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file)), overwrite: true);
        var start = new ProcessStartInfo(Path.Combine(folder, Offer.File("StandIn"))) { RedirectStandardOutput = true };
        start.Environment["STAND_IN"] = "sleep";
        var process = Process.Start(start) ?? throw new InvalidOperationException("The stand-in did not start.");
        // It says its number once it runs.
        if (process.StandardOutput.ReadLine() is null) throw new InvalidOperationException("The stand-in said nothing.");
        return new(process);
    }

    public void Dispose()
    {
        _process.Kill();
        _process.WaitForExit();
        _process.Dispose();
    }
}
