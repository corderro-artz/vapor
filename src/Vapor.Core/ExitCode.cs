namespace Vapor.Core;

/// <summary>What the number that vapor ends with means. Scripts rely on it, so a number never changes its meaning.</summary>
public enum ExitCode
{
    /// <summary>Done, also when there was nothing to do.</summary>
    Done = 0,

    /// <summary>Something failed that has no code of its own.</summary>
    Failed = 1,

    /// <summary>The command is typed wrong, or doesn't fit this kind of product.</summary>
    WrongUse = 2,

    /// <summary>No such product, version or catalog, or none for this computer.</summary>
    NotFound = 3,

    /// <summary>Refused for safety: a wrong hash, a bad archive, a pulled version.</summary>
    Refused = 4,

    /// <summary>It needs an answer and got none, or the answer was no.</summary>
    NoAnswer = 5,

    /// <summary>The network or a server can't be reached.</summary>
    NoNetwork = 6,

    /// <summary>Another vapor is working, or the product is running.</summary>
    Busy = 7,

    /// <summary>A tool it depends on is missing or failed.</summary>
    ToolFailed = 8,

    /// <summary>Stopped with Ctrl+C.</summary>
    Stopped = 130,
}
