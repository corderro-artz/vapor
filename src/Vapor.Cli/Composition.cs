using System.CommandLine;
using System.Reflection;
using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Safety;
using Vapor.Machine;
using Vapor.Machine.Installed;
using Vapor.Machine.Sources;

namespace Vapor.Cli;

/// <summary>Puts the parts together, and catches what nobody expected.</summary>
internal static class Composition
{
    internal static async Task<int> RunAsync(string[] args)
    {
        var location = Environment.GetEnvironmentVariable("VAPOR_CATALOG");
        if (location is not null) Console.Error.WriteLine("Using VAPOR_CATALOG.");
        var line = new CommandLine();
        var parsed = line.Root.Parse(args);
        var shared = line.Read(parsed);
        if (parsed.Errors.Count != 0) return WrongUse(parsed, location, shared.Json);

        var folders = Folders.Find();
        var log = new Log(folders.Logs, TimeProvider.System, shared.Verbose ? Console.Error.WriteLine : null);
        log.Add($"vapor {Version} {string.Join(' ', args)}");
        try
        {
            using var http = Source.CreateClient();
            var computer = new Computer(folders, Path.Combine(AppContext.BaseDirectory, "vapor-launcher.exe"),
                Environment.GetEnvironmentVariable("PATH") ?? "");
            line.Session = new(http, computer, log, location, shared);
            return await parsed.InvokeAsync(new() { EnableDefaultExceptionHandler = false }).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // The last place that can say something about a bug. The log gets all of it.
        catch (Exception error)
#pragma warning restore CA1031
        {
            log.Add(error);
            log.Keep();
            Session.Say($"{Problem.Bug.Message} What happened is in {log.Path}");
            if (shared.Json) JsonScreen.Write(new Result(parsed.CommandResult.Command.Name, [], Problem.Bug), location, null);
            return (int)ExitCode.Failed;
        }
    }

    private static string Version => typeof(Composition).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    private static int WrongUse(ParseResult parsed, string? location, bool json)
    {
        foreach (var error in parsed.Errors) Console.Error.WriteLine(SafeText.Display(error.Message));
        if (json) JsonScreen.Write(new Result(parsed.CommandResult.Command.Name, [], Problem.WrongUse), location, null);
        return (int)ExitCode.WrongUse;
    }
}

/// <summary>Every command with its options. Each one is a few lines here.</summary>
internal sealed class CommandLine
{
    private readonly Option<bool> _json = new("--json") { Recursive = true, Description = "Write one JSON object, and ask nothing." };
    private readonly Option<bool> _offline = new("--offline") { Recursive = true, Description = "Use only what is on this computer." };
    private readonly Option<bool> _verbose = new("--verbose") { Recursive = true, Description = "Show each step." };

    internal CommandLine()
    {
        Root = new("Install and browse Vaporsoft products.") { _json, _offline, _verbose };
        Root.SetAction((_, stop) => Browse.RunAsync(Session, "vapor", null, stop));
        Add("search", "Find text in product ids, names and summaries.", "text");
        Add("info", "Show details and the five newest versions.", "product");
        Root.Subcommands.Add(InstallCommand());
        Root.Subcommands.Add(UpgradeCommand());
        Root.Subcommands.Add(RollbackCommand());
        Root.Subcommands.Add(RemoveCommand());
        var list = new Command("list", "Show what is installed, and what has news.");
        list.SetAction((_, stop) => Listing.RunAsync(Session, stop));
        Root.Subcommands.Add(list);
    }

    internal RootCommand Root { get; }

    internal Session Session { private get; set; } = null!;

    internal Shared Read(ParseResult parsed) => new(parsed.GetValue(_json), parsed.GetValue(_offline), parsed.GetValue(_verbose));

    private void Add(string name, string description, string parameter)
    {
        var argument = new Argument<string>(parameter);
        var command = new Command(name, description) { argument };
        command.SetAction((parsed, stop) => Browse.RunAsync(Session, name, parsed.GetValue(argument), stop));
        Root.Subcommands.Add(command);
    }

    private Command InstallCommand()
    {
        var names = new Argument<string[]>("product") { Arity = ArgumentArity.OneOrMore, Description = "Such as nfty, or nfty@2.13.0 for one version." };
        var pre = new Option<bool>("--pre") { Description = "Count prereleases when choosing the newest version." };
        var allowClash = new Option<bool>("--allow-clash") { Description = "Install even if another program has the command." };
        var yes = new Option<bool>("--yes", "-y") { Description = "Answer yes to every question but a command that is taken." };
        var dryRun = new Option<bool>("--dry-run") { Description = "Show what would happen, and stop." };
        var command = new Command("install", "Put products on this computer.") { names, pre, allowClash, yes, dryRun };
        command.SetAction((parsed, stop) =>
        {
            if (Environment.IsPrivilegedProcess)
                Session.Say("vapor runs with administrator rights. What it installs is only for the account that it runs as.");
            var options = new InstallOptions(parsed.GetValue(names)!, parsed.GetValue(pre),
                new(parsed.GetValue(allowClash), parsed.GetValue(yes)), parsed.GetValue(dryRun));
            return new Install(Session, options, new(AnsiConsole.Console, Errors(), Session)).RunAsync(stop);
        });
        return command;
    }

    private Command UpgradeCommand()
    {
        var names = new Argument<string[]>("product") { Arity = ArgumentArity.ZeroOrMore, Description = "Such as nfty. Without one, everything." };
        var pre = new Option<bool>("--pre") { Description = "Count prereleases when choosing the newest version." };
        var allowClash = new Option<bool>("--allow-clash") { Description = "Upgrade even if another program has a new command." };
        var yes = new Option<bool>("--yes", "-y") { Description = "Answer yes to every question but a command that is taken." };
        var dryRun = new Option<bool>("--dry-run") { Description = "Show what would happen, and stop." };
        var command = new Command("upgrade", "Move products to their newest version.") { names, pre, allowClash, yes, dryRun };
        command.Aliases.Add("update");
        command.SetAction((parsed, stop) =>
        {
            var options = new UpgradeOptions(parsed.GetValue(names)!, parsed.GetValue(pre),
                new(parsed.GetValue(allowClash), parsed.GetValue(yes)), parsed.GetValue(dryRun));
            var errors = Errors();
            return new Upgrade(Session, options, new(AnsiConsole.Console, errors, Session), new(AnsiConsole.Console, errors)).RunAsync(stop);
        });
        return command;
    }

    private Command RollbackCommand()
    {
        var name = new Argument<string>("product") { Description = "Such as nfty." };
        var yes = new Option<bool>("--yes", "-y") { Description = "Go back also to a version that was pulled." };
        var command = new Command("rollback", "Go back to the version you had before.") { name, yes };
        command.SetAction((parsed, stop) =>
        {
            var errors = Errors();
            return new Rollback(Session, parsed.GetValue(name)!, parsed.GetValue(yes),
                new(AnsiConsole.Console, errors, Session), new(AnsiConsole.Console, errors)).RunAsync(stop);
        });
        return command;
    }

    private Command RemoveCommand()
    {
        var names = new Argument<string[]>("product") { Arity = ArgumentArity.OneOrMore, Description = "Such as nfty." };
        var purge = new Option<bool>("--purge") { Description = "Delete the folders it keeps, with your settings, too." };
        var yes = new Option<bool>("--yes", "-y") { Description = "Answer yes to the question that --purge asks." };
        var dryRun = new Option<bool>("--dry-run") { Description = "Show what would happen, and stop." };
        var command = new Command("remove", "Take products off this computer.") { names, purge, yes, dryRun };
        command.Aliases.Add("uninstall");
        command.SetAction((parsed, stop) =>
        {
            var options = new RemoveOptions(parsed.GetValue(names)!, parsed.GetValue(purge), parsed.GetValue(yes), parsed.GetValue(dryRun));
            return new Remove(Session, options, new(AnsiConsole.Console, Errors())).RunAsync(stop);
        });
        return command;
    }

    private static IAnsiConsole Errors() => AnsiConsole.Create(new() { Out = new AnsiConsoleOutput(Console.Error) });
}
