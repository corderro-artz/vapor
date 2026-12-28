using System.CommandLine;
using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Core.Safety;

namespace Vapor.Cli;

internal static class Composition
{
    internal static async Task<int> RunAsync(string[] args)
    {
        var location = Environment.GetEnvironmentVariable("VAPOR_CATALOG");
        if (location is not null) Console.Error.WriteLine("Using VAPOR_CATALOG.");
        var json = new Option<bool>("--json") { Recursive = true, Description = "Write one JSON object." };
        var offline = new Option<bool>("--offline") { Recursive = true, Description = "Use only a local or saved catalog." };
        var verbose = new Option<bool>("--verbose") { Recursive = true, Description = "Show the catalog source." };
        var root = new RootCommand("Browse Vaporsoft products.");
        root.Options.Add(json);
        root.Options.Add(offline);
        root.Options.Add(verbose);

        Task<int> Run(ParseResult parsed, string command, string? argument, CancellationToken stop) =>
            Browse.RunAsync(new(command, argument, Browse.Platform()), location, parsed.GetValue(offline), parsed.GetValue(json),
                parsed.GetValue(verbose), stop);

        root.SetAction((parsed, stop) => Run(parsed, "vapor", null, stop));
        Add(root, "search", "Find text in product ids, names and summaries.", "text", Run);
        Add(root, "info", "Show details and the five newest versions.", "product", Run);
        var result = root.Parse(args);
        if (result.Errors.Count == 0) return await result.InvokeAsync().ConfigureAwait(false);
        foreach (var error in result.Errors) Console.Error.WriteLine(SafeText.Display(error.Message));
        if (result.GetValue(json)) JsonScreen.Write(new(result.CommandResult.Command.Name, [], Problem.WrongUse), location, null);
        return (int)ExitCode.WrongUse;
    }

    private static void Add(RootCommand root, string name, string description, string parameter,
        Func<ParseResult, string, string?, CancellationToken, Task<int>> run)
    {
        var command = new Command(name, description);
        var argument = new Argument<string>(parameter);
        command.Arguments.Add(argument);
        command.SetAction((parsed, stop) => run(parsed, name, parsed.GetValue(argument), stop));
        root.Subcommands.Add(command);
    }
}
