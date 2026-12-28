using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Vapor.StandIn;

// What to do comes from the environment, because the arguments are what the tests look at.
Console.OutputEncoding = new System.Text.UTF8Encoding(false);
return Environment.GetEnvironmentVariable("STAND_IN") switch
{
    "wait" => Wait(),
    "press" => Press(args[0]),
    "leave" => Leave(),
    "sleep" => Sleep(),
    _ => Repeat(args),
};

// Says what it was given, and ends with the code the test asked for.
static int Repeat(string[] args)
{
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        args,
        input = Console.IsInputRedirected ? Console.In.ReadToEnd() : null,
        folder = Environment.CurrentDirectory,
    }));
    Console.Error.WriteLine("to standard error");
    return int.Parse(Environment.GetEnvironmentVariable("STAND_IN_EXIT") ?? "0", CultureInfo.InvariantCulture);
}

// Ends by itself with 42 when Ctrl+C is pressed, as a program does that saves its work first.
static int Wait()
{
    using var pressed = new ManualResetEventSlim();
    Console.CancelKeyPress += (_, press) =>
    {
        press.Cancel = true;
        pressed.Set();
    };
    Console.WriteLine("ready");
    if (!pressed.Wait(TimeSpan.FromSeconds(30))) return 1;
    Thread.Sleep(500);
    return 42;
}

// Starts a launcher in this program's own console, presses Ctrl+C there and gives back the launcher's code.
static int Press(string launcher)
{
    ConsoleKeys.Listen();
    Console.CancelKeyPress += (_, press) => press.Cancel = true;
    var start = new ProcessStartInfo(launcher) { RedirectStandardOutput = true };
    start.Environment["STAND_IN"] = "wait";
    using var process = Process.Start(start)!;
    if (process.StandardOutput.ReadLine() != "ready") return 2;
    ConsoleKeys.Press();
    process.WaitForExit();
    return process.ExitCode;
}

// Leaves another program running, as a command does that opens a window.
static int Leave()
{
    var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true };
    start.Environment["STAND_IN"] = "sleep";
    using var process = Process.Start(start)!;
    Console.WriteLine(process.StandardOutput.ReadLine());
    return 0;
}

static int Sleep()
{
    Console.WriteLine(Environment.ProcessId);
    Thread.Sleep(TimeSpan.FromSeconds(30));
    return 0;
}
