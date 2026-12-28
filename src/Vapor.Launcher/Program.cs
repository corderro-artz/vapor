using System.ComponentModel;
using System.Diagnostics;

// vapor copies this program to bin\nfty.exe, and writes the full path of the program to start to bin\nfty.target.
var self = Environment.ProcessPath!;
var name = Path.GetFileNameWithoutExtension(self);
string program;
try
{
    program = File.ReadAllText(Path.ChangeExtension(self, ".target")).Trim();
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    return Fail($"{name}.target can't be read.");
}
if (!Path.IsPathFullyQualified(program)) return Fail($"{name}.target doesn't name a program.");

// Ctrl+C goes to the program as well. It decides what happens then, so this one stays to pass on its exit code.
Console.CancelKeyPress += (_, press) => press.Cancel = true;
var start = new ProcessStartInfo(program, args) { UseShellExecute = false };
try
{
    using var process = Process.Start(start)!;
    if (OperatingSystem.IsWindows()) Vapor.Launcher.Job.Hold(process);
    process.WaitForExit();
    return process.ExitCode;
}
catch (Win32Exception error)
{
    return Fail($"{program} can't be started: {error.Message}");
}

int Fail(string reason)
{
    Console.Error.WriteLine($"{name} can't start. {reason}");
    Console.Error.WriteLine("Install it again with vapor.");
    return 1;
}
