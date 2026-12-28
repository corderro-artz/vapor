using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Core;
using Vapor.Machine.Kinds;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Screen;

/// <summary>What a removal says. Results go to standard output, and failures to standard error.</summary>
internal sealed class RemoveScreen(IAnsiConsole output, IAnsiConsole errors)
{
    internal void Show(IReadOnlyList<Removal> removals, Session session, CatalogSnapshot? snapshot, Problem? error)
    {
        if (snapshot is not null) Diagnostics.Write(snapshot);
        if (error is not null) Session.Say(error.Message);
        if (session.Json) JsonScreen.Write(removals, session.Location, snapshot, error);
        else foreach (var removal in removals) Write(removal);
    }

    internal void Write(Removal removal)
    {
        var name = Lines.Short(removal.Name);
        if (removal.Problem is { } problem) Fail(name, problem);
        else if (removal.Action == "planned") Plan(name, removal);
        else Done(name, removal);
    }

    private void Fail(string name, Problem problem)
    {
        var isRemoved = problem.Code == Problem.PurgeFailed.Code;
        var headline = isRemoved ? $"{name} is removed, but not all of what it kept" : $"{name} was not removed";
        // After a disk that failed, nobody can say how far it came.
        new FailureScreen(errors).Write(headline, problem, nothingChanged: !isRemoved && problem.Code != Problem.Disk.Code);
    }

    private void Plan(string name, Removal removal)
    {
        var lines = new Lines(output);
        lines.Headline($"{name} would be removed");
        if (removal.There?.Installed is { } installed)
        {
            lines.Line($"  Version {installed.Current.Version}");
            foreach (var command in installed.Commands.Keys) lines.Line($"  Command {command}");
            foreach (var shortcut in installed.Shortcuts.Keys) lines.Line($"  Shortcut {shortcut}");
        }
        if (removal.There?.Kept is { } kept) lines.Line($"  {(removal.Purge ? "Deletes" : "Keeps")} {kept.Path}, {Hints.Size(kept.Size)}");
    }

    private void Done(string name, Removal removal)
    {
        var lines = new Lines(output);
        var wasInstalled = removal.There?.Installed is not null;
        var kept = removal.There?.Kept;
        if (!removal.Purge || kept is null)
        {
            lines.Headline(wasInstalled ? $"{name} is removed" : $"{name} isn't installed");
            if (kept is not null) Remember(lines, name, kept);
            return;
        }
        lines.Headline(wasInstalled ? $"{name} is removed" : $"What {name} kept is deleted");
        if (wasInstalled) lines.Line("  Its settings are deleted too.");
    }

    private static void Remember(Lines lines, string name, KeptFolder kept)
    {
        lines.Line($"  Its settings are still in {kept.Path}");
        lines.Line($"  Delete them with vapor remove {name} --purge");
    }
}
