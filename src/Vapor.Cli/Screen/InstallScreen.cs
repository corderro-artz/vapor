using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Core;
using Vapor.Core.Plans;
using Vapor.Machine;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Screen;

/// <summary>What an install says. Results go to standard output, and everything else to standard error.</summary>
internal sealed class InstallScreen(IAnsiConsole output, IAnsiConsole errors, Session session)
{
    internal ProgressScreen Start(InstallPlan plan)
    {
        // With --json only problems are worth a line.
        if (session.Json) return new(AnsiConsole.Create(new() { Out = new AnsiConsoleOutput(TextWriter.Null) }), false);
        var record = plan.Record;
        new Lines(errors).Headline($"{record.Id} {record.Current.Version}  {Hints.System(record.Current.Platform)}, from {record.Source}");
        if (plan.Substitute) new Lines(errors).Line("  There is none for Windows on Arm, so this is the one for x64.");
        return new(errors, moving: !Console.IsErrorRedirected && errors.Profile.Capabilities.Ansi);
    }

    internal void Show(IReadOnlyList<Outcome> outcomes, CatalogSnapshot? snapshot, Problem? error)
    {
        if (snapshot is not null) Diagnostics.Write(snapshot);
        if (error is not null) Session.Say(error.Message);
        if (session.Json) JsonScreen.Write("install", outcomes, session.Location, snapshot, error);
        else foreach (var outcome in outcomes) Write(outcome);
    }

    private void Write(Outcome outcome)
    {
        if (outcome.Problem is { } problem) new FailureScreen(errors).Write(outcome, problem);
        else if (outcome.There is { } there) Write(outcome.Request!, there);
        else if (outcome.Plan is { } plan) Write(plan, outcome);
    }

    private void Write(InstallRequest request, AlreadyInstalled there)
    {
        var lines = new Lines(output);
        lines.Headline($"{request.Product.Id} {there.Installed.Current.Version} is already installed");
        if (there.Pulled is { } reason) lines.Line($"  This version was pulled: {reason}");
        if (there.Newer is { } newer) lines.Line($"  {newer} is out. vapor upgrade {request.Product.Id} moves to it.");
    }

    private void Write(Change plan, Outcome outcome)
    {
        var lines = new Lines(output);
        var (record, name) = (plan.Record, $"{plan.Record.Id} {plan.Record.Current.Version}");
        lines.Headline(outcome.IsDone ? $"{name} is installed" : $"{name} would be installed");
        if (outcome.IsDone) Done(lines, record, outcome);
        else Planned(lines, plan);
        foreach (var shortcut in plan.SkippedShortcuts) lines.Line($"  There is a shortcut {shortcut} already, so vapor {(outcome.IsDone ? "left" : "would leave")} it as it is.");
    }

    private void Done(Lines lines, InstalledProduct record, Outcome outcome)
    {
        lines.Line("  " + Hints.HowToStart(record, session.Computer));
        if (outcome.Previous is { } previous) lines.Line($"  It was {previous}. vapor rollback {record.Id} goes back.");
        if (outcome.IsOpen) lines.Line($"  Restart {record.Id} to use {record.Current.Version}.");
    }

    private static void Planned(Lines lines, Change plan)
    {
        var record = plan.Record;
        lines.Line(plan is InstallPlan install
            ? FormattableString.Invariant($"  {install.Download.Size / 1_000_000} MB from {install.Download.Url}")
            : "  It is on this computer already.");
        foreach (var command in record.Commands.Keys) lines.Line($"  Command {command}");
        foreach (var shortcut in record.Shortcuts.Keys) lines.Line($"  Shortcut {shortcut}");
        foreach (var folder in record.Keep) lines.Line($"  Keeps {folder}");
        foreach (var clash in plan.Clashes) lines.Line($"  {Question.Describe(clash)} vapor would ask first.");
    }
}
