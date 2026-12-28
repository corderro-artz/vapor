namespace Vapor.Machine.Systems;

/// <summary>What is in the place of a command or a shortcut.</summary>
/// <param name="Exists">Something is there.</param>
/// <param name="Program">The full path of the program it starts, if that can be told.</param>
internal readonly record struct Slot(bool Exists, string? Program);

/// <param name="Name">What people see.</param>
/// <param name="Program">The full path of the program.</param>
/// <param name="Id">How Windows knows the program as the same one in every version.</param>
internal sealed record Shortcut(string Name, string Program, string Id);

/// <summary>Everything that Windows, Linux and macOS do in ways of their own.</summary>
internal interface ISystem
{
    public bool CanMakeCommands { get; }

    public bool CanMakeShortcuts { get; }

    /// <summary>The endings a program can have, in the order that a terminal tries them.</summary>
    public IReadOnlyList<string> Endings { get; }

    public string CommandPath(string name);

    public Slot Command(string name);

    /// <summary>Makes the command, or points one that vapor made at another program. That happens in one step.</summary>
    public void MakeCommand(string name, string program);

    public Slot Shortcut(string name);

    public void MakeShortcut(Shortcut shortcut);

    /// <summary>Makes a folder that leads to another one. It needs no special rights.</summary>
    public void LinkFolder(string link, string target);
}
