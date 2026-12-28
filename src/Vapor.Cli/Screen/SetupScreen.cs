using Spectre.Console;
using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Screen;

/// <summary>What <c>setup</c> did, or would do.</summary>
internal sealed class SetupScreen(IAnsiConsole output, IAnsiConsole errors)
{
    internal void Show(Answer<SetupReport> answer, bool check, Session session)
    {
        if (answer is Problem failed) Session.Say(failed.Message);
        if (session.Json) JsonScreen.Write(answer, check, session.Location);
        else if (answer is Problem problem) Fail(problem);
        else if (answer is SetupReport report) Write(report, check);
    }

    private void Fail(Problem problem)
    {
        var isUnsure = problem.Code == Problem.Disk.Code || problem.Code == Problem.Unfinished.Code;
        new FailureScreen(errors).Write("vapor was not set up", problem, nothingChanged: !isUnsure);
    }

    internal void Write(SetupReport report, bool check)
    {
        var lines = new Lines(output);
        lines.Headline(Headline(report, check));
        foreach (var step in report.Steps.Where(step => step.Work != SetupWork.Path || report.ByHand is null))
            lines.Line("  " + (check ? Would(step) : Did(step)));
        if (report.ByHand is { } line)
        {
            lines.Line("  Add this line to the start-up file of your shell:");
            lines.Line("  " + line);
        }
        if (report.Left is { } left) lines.Line("  " + Why(left));
    }

    private static string Headline(SetupReport report, bool check)
    {
        if (report.Steps.Count == 0) return $"vapor {report.Version} is in place, with nothing to do";
        return check ? "vapor setup would" : $"vapor {report.Version} is set up";
    }

    private static string Would(SetupStep step) => step.Work switch
    {
        SetupWork.Place => $"Copy vapor {step.Name} into place",
        SetupWork.Clear => $"Clear away {step.Name}",
        SetupWork.Command => $"Make the command {step.Name}",
        SetupWork.Shortcut => $"Make the shortcut {step.Name}",
        SetupWork.Link => $"Link {step.Name}",
        _ => $"Add {step.Name} to your PATH",
    };

    private static string Did(SetupStep step) => step.Work switch
    {
        SetupWork.Place => $"Copied vapor {step.Name} into place",
        SetupWork.Clear => $"Cleared away {step.Name}",
        SetupWork.Command => $"Made the command {step.Name}",
        SetupWork.Shortcut => $"Made the shortcut {step.Name}",
        SetupWork.Link => $"Linked {step.Name}",
        _ => $"Added {step.Name} to your PATH. Open a new terminal to use it.",
    };

    private static string Why(Clash left) => left switch
    {
        { Product: { } product } => $"{product} has the command {left.Command}. Use vaporsoft, or run vaporsoft setup --allow-clash.",
        { Other: { } other } => $"{other.File} already has the command {left.Command}. Use vaporsoft, or run vaporsoft setup --allow-clash.",
        _ => $"A file that vapor didn't make is where the command {left.Command} goes, so use vaporsoft.",
    };
}
