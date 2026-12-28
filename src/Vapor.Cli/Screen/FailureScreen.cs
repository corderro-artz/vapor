using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Core;
using Vapor.Core.Catalog;

namespace Vapor.Cli.Screen;

/// <summary>What happened, why, and what to do.</summary>
internal sealed class FailureScreen(IAnsiConsole console)
{
    internal void Write(Outcome outcome, Problem problem)
    {
        var lines = new Lines(console);
        var name = Lines.Short(outcome.Name);
        var isInstalled = problem.Code == Problem.Unfinished.Code;
        lines.Headline(isInstalled ? $"{name} is installed, but not finished" : $"{name} was not installed");
        lines.Line();
        lines.Line("  " + problem.Message);
        foreach (var line in problem.Detail?.Split('\n') ?? []) lines.Line("  " + line);
        if (!isInstalled) WhatNow(lines, problem.Exit == ExitCode.Refused && outcome.Plan is not null ? outcome.Request?.Product : null);
    }

    /// <param name="lines">Where it goes.</param>
    /// <param name="publisher">Only for a file that isn't what the catalog says. The publisher has to know that.</param>
    private static void WhatNow(Lines lines, Product? publisher)
    {
        lines.Line();
        lines.Line("  Nothing was changed." + (publisher is null ? "" : " Try again, and if it happens twice, tell the publisher:"));
        if (publisher is not null) lines.Line("  " + (publisher.Repo ?? publisher.Homepage ?? publisher.Publisher));
    }
}
