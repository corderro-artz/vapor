using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Core;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Screen;

/// <summary>What an upgrade and a rollback say. Results go to standard output, and failures to standard error.</summary>
internal sealed class ChangeScreen(IAnsiConsole output, IAnsiConsole errors)
{
    private readonly Lines _lines = new(output);

    internal void Show(string command, IReadOnlyList<Outcome> outcomes, Session session, CatalogSnapshot? snapshot, Problem? error)
    {
        if (snapshot is not null) Diagnostics.Write(snapshot);
        if (error is not null) Session.Say(error.Message);
        if (session.Json) JsonScreen.Write(command, outcomes, session.Location, snapshot, error);
        else if (command == "rollback")
        {
            foreach (var outcome in outcomes) RolledBack(outcome);
        }
        else if (error is null || outcomes.Count != 0) Upgraded(outcomes);
    }

    internal void Upgraded(IReadOnlyList<Outcome> outcomes)
    {
        foreach (var outcome in outcomes.Where(outcome => outcome.Problem is null)) Row(outcome);
        var failed = outcomes.Where(outcome => outcome.Problem is not null).ToArray();
        foreach (var outcome in failed) Fail(outcome, "upgraded");
        Sum(outcomes, failed.Length);
    }

    private void Row(Outcome outcome)
    {
        var name = Lines.Short(outcome.Name);
        var versions = outcome.Previous is { } previous ? $"{previous} → {outcome.Version}" : $"{outcome.Version}";
        _lines.Line($"  {name,-10}{versions,-19}{Word(outcome)}");
        if (outcome.Reason is { } reason) _lines.Line($"    {outcome.Before?.Current.Version} was pulled: {reason}");
        if (outcome.IsOpen) _lines.Line($"    Restart {name} to use {outcome.Version}.");
        if (outcome.Plan is not { } plan) return;
        if (!outcome.IsDone)
        {
            foreach (var clash in plan.Clashes) _lines.Line($"    {Question.Describe(clash)} vapor would ask first.");
        }
        foreach (var shortcut in plan.SkippedShortcuts) _lines.Line($"    There is a shortcut {shortcut} already, which stays as it is.");
    }

    private static string Word(Outcome outcome) => outcome switch
    {
        { IsDone: true } => "done",
        { Plan: not null } => "would upgrade",
        { Note: { } note } => note,
        { There.Skipped: { } skipped } => $"{skipped} skipped after a rollback",
        _ => "newest",
    };

    private void Sum(IReadOnlyList<Outcome> outcomes, int failed)
    {
        var changed = outcomes.Where(outcome => outcome.Problem is null && outcome.Plan is not null).ToArray();
        if (changed.Length == 0 && failed != 0) return;
        _lines.Line();
        _lines.Headline(Total(outcomes.Count, changed));
    }

    private static string Total(int all, Outcome[] changed)
    {
        if (all == 0) return "Nothing is installed yet";
        if (changed.Length == 0) return "Everything is up to date";
        if (!changed[0].IsDone) return $"{changed.Length} would be upgraded";
        var name = changed.Length == 1 ? Lines.Short(changed[0].Name) : "<product>";
        return $"{changed.Length} upgraded    undo with vapor rollback {name}";
    }

    internal void RolledBack(Outcome outcome)
    {
        if (outcome.Problem is not null || outcome.Plan is not { } plan)
        {
            Fail(outcome, "rolled back");
            return;
        }
        var (name, record, left) = (Lines.Short(outcome.Name), plan.Record, outcome.Before?.Current.Version);
        _lines.Headline($"{name} is back at {record.Current.Version}");
        if (record.Skip is not null) _lines.Line($"  {left} is skipped until a newer one comes out.");
        if (record.Keep.Count != 0) _lines.Line($"  Its settings stay as they are. {left} may have changed them.");
        if (outcome.IsOpen) _lines.Line($"  Restart {name} to use {record.Current.Version}.");
        foreach (var shortcut in plan.SkippedShortcuts) _lines.Line($"  There is a shortcut {shortcut} already, which stays as it is.");
    }

    private void Fail(Outcome outcome, string done)
    {
        if (outcome.Problem is not { } problem) return;
        var name = Lines.Short(outcome.Name);
        var isChanged = problem.Code == Problem.Unfinished.Code;
        var headline = isChanged ? $"{name} is {done}, but not finished" : $"{name} was not {done}";
        // After a disk that failed, nobody can say how far it came.
        new FailureScreen(errors).Write(headline, problem, nothingChanged: !isChanged && problem.Code != Problem.Disk.Code);
    }
}
