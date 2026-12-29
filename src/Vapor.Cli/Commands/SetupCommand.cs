using System.CommandLine;
using Spectre.Console;
using Vapor.Cli.Screen;

namespace Vapor.Cli.Commands;

/// <summary><c>setup</c> with its options.</summary>
internal static class SetupCommand
{
    internal static Command Make(Func<Session> session)
    {
        var check = new Option<bool>("--check") { Description = "Change nothing, and end with 1 if there is something to do." };
        var noPath = new Option<bool>("--no-path") { Description = "Leave your PATH as it is." };
        var allowClash = new Option<bool>("--allow-clash") { Description = "Take the command vapor even if another program has it." };
        // For the install scripts, which know the file they downloaded.
        var sha256 = new Option<string>("--sha256") { Hidden = true };
        var command = new Command("setup", "Put vapor itself in place, and repair it.") { check, noPath, allowClash, sha256 };
        command.SetAction((parsed, stop) =>
        {
            if (Environment.IsPrivilegedProcess)
                Session.Say("vapor runs with administrator rights. What it sets up is only for the account that it runs as.");
            var options = new SetupOptions(parsed.GetValue(check), parsed.GetValue(noPath), parsed.GetValue(allowClash), parsed.GetValue(sha256));
            var errors = AnsiConsole.Create(new() { Out = new AnsiConsoleOutput(Console.Error) });
            return new Setup(session(), options, new(AnsiConsole.Console, errors)).RunAsync(stop);
        });
        return command;
    }
}
