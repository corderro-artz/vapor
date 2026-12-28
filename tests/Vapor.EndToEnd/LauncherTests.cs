using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Vapor.EndToEnd;

/// <summary>The Windows launcher: a copy of it stands in for each command.</summary>
public sealed class LauncherTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("vapor launcher ");
    private readonly string _command;

    public LauncherTests() => _command = Path.Combine(_root.FullName, "tool.exe");

    public void Dispose()
    {
        // Windows lets go of a program's file a moment after the program ends.
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                _root.Delete(recursive: true);
                return;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException && attempt < 20)
            {
                Thread.Sleep(100);
            }
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain", "two words", "")]
    [InlineData("a\"quote", "\"", "back\\slash\\", "with space\\", "\\\\\"")]
    [InlineData("%PATH%", "^&|<>", "*", "--json", "ünï ☃")]
    public async Task PassesOnEveryArgument(params string[] arguments)
    {
        Install(StandIn);
        var run = await RunAsync(new() { ["STAND_IN_EXIT"] = "0" }, "", arguments);
        Assert.Equal(arguments, Said(run).GetProperty("args").EnumerateArray().Select(a => a.GetString()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public async Task GivesBackTheExitCode(int code)
    {
        Install(StandIn);
        var run = await RunAsync(new() { ["STAND_IN_EXIT"] = code.ToString(CultureInfo.InvariantCulture) }, "");
        Assert.Equal(code, run.Exit);
    }

    [Fact]
    public async Task LeavesInputOutputAndFolderAlone()
    {
        Install(StandIn);
        var run = await RunAsync([], "typed");
        Assert.Equal("typed", Said(run).GetProperty("input").GetString());
        Assert.Equal(_root.FullName, Said(run).GetProperty("folder").GetString());
        Assert.Equal("to standard error" + Environment.NewLine, run.Errors);
    }

    [Fact]
    public async Task StartsTheNewProgramOnceTheTextFileNamesIt()
    {
        Install(Path.Combine(_root.FullName, "old.exe"));
        Assert.Equal(1, (await RunAsync([], "")).Exit);
        File.WriteAllText(Target, StandIn + "\n");
        Assert.Equal(0, (await RunAsync([], "")).Exit);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("tool.exe")]
    [InlineData("C:\\no such folder\\tool.exe")]
    public async Task SaysWhenThereIsNothingToStart(string? target)
    {
        Install(target);
        var run = await RunAsync([], "");
        Assert.Equal(1, run.Exit);
        Assert.Empty(run.Output);
        Assert.Contains("tool", run.Errors, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WaitsForTheProgramAfterCtrlC()
    {
        Install(StandIn);
        // The stand-in has a console of its own here, so that nothing else gets the key.
        var start = new ProcessStartInfo(StandIn, [_command]) { CreateNoWindow = true };
        start.Environment["STAND_IN"] = "press";
        using var process = Process.Start(start)!;
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.Equal(42, process.ExitCode);
    }

    [Fact]
    public async Task TakesTheProgramWithItWhenItIsKilled()
    {
        Install(StandIn);
        using var launcher = Process.Start(Start(new() { ["STAND_IN"] = "sleep" }))!;
        using var program = await ProgramAsync(launcher);
        launcher.Kill();
        await program.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(10),
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task LeavesAProgramOpenThatTheCommandOpened()
    {
        Install(StandIn);
        using var launcher = Process.Start(Start(new() { ["STAND_IN"] = "leave" }))!;
        using var opened = await ProgramAsync(launcher);
        await launcher.WaitForExitAsync(TestContext.Current.CancellationToken);
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.False(opened.HasExited);
        opened.Kill();
        await opened.WaitForExitAsync(TestContext.Current.CancellationToken);
    }

    private static string StandIn => Path.Combine(AppContext.BaseDirectory, "StandIn.exe");

    private string Target => Path.ChangeExtension(_command, ".target");

    private void Install(string? target)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows has a launcher.");
        File.Copy(VaporProgram.Launcher, _command);
        if (target is not null) File.WriteAllText(Target, target + "\n");
    }

    private ProcessStartInfo Start(Dictionary<string, string> environment, params string[] arguments)
    {
        var start = new ProcessStartInfo(_command, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            WorkingDirectory = _root.FullName,
        };
        foreach (var (name, value) in environment) start.Environment[name] = value;
        return start;
    }

    private async Task<Run> RunAsync(Dictionary<string, string> environment, string input, params string[] arguments)
    {
        var stop = TestContext.Current.CancellationToken;
        using var process = Process.Start(Start(environment, arguments))!;
        await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync(stop);
        var errors = process.StandardError.ReadToEndAsync(stop);
        await process.WaitForExitAsync(stop);
        return new(process.ExitCode, await output, await errors);
    }

    private static JsonElement Said(Run run) => JsonElement.Parse(run.Output);

    private static async Task<Process> ProgramAsync(Process launcher)
    {
        var line = await launcher.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken);
        return Process.GetProcessById(int.Parse(line!, CultureInfo.InvariantCulture));
    }
}
