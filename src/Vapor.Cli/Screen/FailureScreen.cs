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
        Explain(lines, isInstalled ? $"{name} is installed, but not finished" : $"{name} was not installed", problem);
        if (!isInstalled) WhatNow(lines, problem.Exit == ExitCode.Refused && outcome.Plan is not null ? outcome.Request?.Product : null);
    }

    internal void Write(string headline, Problem problem, bool nothingChanged)
    {
        var lines = new Lines(console);
        Explain(lines, headline, problem);
        if (nothingChanged) WhatNow(lines, null);
    }

    private static void Explain(Lines lines, string headline, Problem problem)
    {
        lines.Headline(headline);
        lines.Line();
        lines.Line("  " + problem.Message);
        foreach (var line in problem.Detail?.Split('\n') ?? []) lines.Line("  " + line);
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
