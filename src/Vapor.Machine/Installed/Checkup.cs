using Vapor.Core.Plans;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Installed;

/// <summary>What there is to mend.</summary>
public enum SetupWork
{
    /// <summary>Copy vapor into place.</summary>
    Place,

    /// <summary>Clear away what a stopped run left.</summary>
    Clear,

    /// <summary>Make a command.</summary>
    Command,

    /// <summary>Make a shortcut.</summary>
    Shortcut,

    /// <summary>Lead a version back to a folder it keeps.</summary>
    Link,

    /// <summary>Put the folder with the commands on the PATH.</summary>
    Path,
}

/// <param name="Work">What kind.</param>
/// <param name="Name">The command, shortcut, folder or version.</param>
public sealed record SetupStep(SetupWork Work, string Name);

/// <summary>Compares the records with the disk and says what differs. It changes nothing.</summary>
internal sealed class Checkup(Folders folders, ISystem system)
{
    internal IEnumerable<SetupStep> Of(InstalledProduct product)
    {
        foreach (var (name, path) in product.Commands)
        {
            var there = system.Command(name);
            // A file that vapor didn't make stays where it is, so there is nothing to do about it.
            var isTheirs = there.Exists && folders.Owner(there.Program) is null;
            if (!isTheirs && !Folders.AreSame(there.Program, folders.Program(product, path))) yield return new(SetupWork.Command, name);
        }
        foreach (var (name, path) in product.Shortcuts)
        {
            var there = system.Shortcut(name);
            var isTheirs = there.Exists && folders.Owner(there.Program) != product.FullName;
            if (!isTheirs && !Folders.AreSame(there.Program, folders.Program(product, path))) yield return new(SetupWork.Shortcut, name);
        }
    }
}
