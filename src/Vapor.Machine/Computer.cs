using Vapor.Machine.Downloads;
using Vapor.Machine.Installed;
using Vapor.Machine.Kinds;
using Vapor.Machine.Systems;

namespace Vapor.Machine;

/// <summary>Puts the parts that work on this computer together.</summary>
public sealed class Computer
{
    private readonly ISystem _system;
    private readonly SearchPath _path;
    private readonly IUserPath _userPath;
    private readonly AppFacts _facts;

    /// <param name="folders">Where things go.</param>
    /// <param name="launcher">The Windows launcher.</param>
    /// <param name="path">What PATH says.</param>
    public Computer(Folders folders, string launcher, string path)
    {
        Folders = folders;
        Records = new(folders);
        _system = ThisSystem.Find(folders, launcher);
        _path = new(path, folders.Commands, _system.Endings);
        _userPath = ThisSystem.FindPath(folders, _path.HasCommands);
        _facts = new(folders, Records, _system, _path);
        Planner = new(folders, Records, _facts);
    }

    public Folders Folders { get; }

    public Records Records { get; }

    public AppPlanner Planner { get; }

    /// <summary>A terminal finds vapor's commands by their name.</summary>
    public bool FindsCommands => _path.HasCommands;

    public string CommandPath(string name) => _system.CommandPath(name);

    internal Slot Command(string name) => _system.Command(name);

    internal Slot Shortcut(string name) => _system.Shortcut(name);

    public AppRemover Remover(TimeProvider clock, Log log, Action waiting) => Remover(clock, log, waiting, _ => { });

    internal AppRemover Remover(TimeProvider clock, Log log, Action waiting, Action<string> reached) =>
        new(Folders, Records, new(Folders, Records, _system, log), new(Folders, Records, _userPath),
            stop => LockFile.TakeAsync(Folders.Lock, clock, waiting, stop), log)
        { Reached = reached };

    public SelfSetup Setup(TimeProvider clock, Log log, Action waiting)
    {
        var reconcile = new Reconcile(Folders, Records, _system, log);
        return new(Records, new(Folders, Records, _facts, reconcile, new(Folders, _system), _userPath),
            new(Folders, Records, reconcile, log), reconcile, new(Folders, _system, _userPath), stop => LockFile.TakeAsync(Folders.Lock, clock, waiting, stop), log);
    }

    public AppInstaller Installer(HttpClient http, TimeProvider clock, Log log, Action waiting) => Installer(http, clock, log, waiting, _ => { });

    internal AppInstaller Installer(HttpClient http, TimeProvider clock, Log log, Action waiting, Action<string> reached) =>
        new(Records, new(http, Folders.Cache, clock), Planner, new(Folders, _system, log),
            new(Records, new(Folders, Records, _system, log), stop => LockFile.TakeAsync(Folders.Lock, clock, waiting, stop), log), log)
        { Reached = reached };
}
