namespace Vapor.Core;

public union Answer<T>(T, Problem) where T : notnull;

/// <param name="Code">Never changes its meaning once released, because scripts rely on it.</param>
/// <param name="Exit">The number that vapor ends with.</param>
/// <param name="Message">What happened, in one line.</param>
/// <param name="Detail">More about this one time, on lines of its own.</param>
public sealed record Problem(string Code, ExitCode Exit, string Message, string? Detail = null)
{
    public static Problem MissingCatalog { get; } = new("missing-catalog", ExitCode.Failed, "catalog.json is missing.");
    public static Problem InvalidCatalog { get; } = new("invalid-catalog", ExitCode.Failed, "catalog.json is invalid.");
    public static Problem NewerFormat { get; } = new("newer-format", ExitCode.Failed, "A newer vapor can read this format.");
    public static Problem InvalidFile { get; } = new("invalid-file", ExitCode.Failed, "The JSON is invalid or has missing, repeated or unknown fields.");
    public static Problem InvalidProduct { get; } = new("invalid-product", ExitCode.Failed, "The product description is invalid.");
    public static Problem InvalidVersion { get; } = new("invalid-version", ExitCode.Failed, "The version must match the file name and follow Semantic Versioning.");
    public static Problem InvalidDownload { get; } = new("invalid-download", ExitCode.Failed, "The download, platform or program is invalid.");
    public static Problem InvalidApp { get; } = new("invalid-app", ExitCode.Failed, "The app has invalid programs, shortcuts or kept folders.");
    public static Problem InvalidPackage { get; } = new("invalid-package", ExitCode.Failed, "The library has invalid packages or choices.");
    public static Problem UnknownProgram { get; } = new("unknown-program", ExitCode.Done, "A newer vapor may know this theme program.");
    public static Problem WebVersion { get; } = new("web-version", ExitCode.Failed, "A web app has no version files.");
    public static Problem MissingAbout { get; } = new("missing-about", ExitCode.Failed, "The product has no about.json.");
    public static Problem ReservedId { get; } = new("reserved-id", ExitCode.Failed, "Only vaporsoft may list vapor or vaporsoft.");
    public static Problem InvalidAddress { get; } = new("invalid-address", ExitCode.Failed, "The catalog address must use HTTPS without a sign-in.");
    public static Problem InvalidArchive { get; } = new("invalid-archive", ExitCode.Failed, "The catalog archive is invalid or unsafe.");
    public static Problem Offline { get; } = new("offline", ExitCode.NoNetwork, "There is no saved catalog for this address.");
    public static Problem Network { get; } = new("network", ExitCode.NoNetwork, "The catalog could not be reached.");
    public static Problem CacheWrite { get; } = new("cache-write", ExitCode.Done, "The catalog could not be saved.");
    public static Problem WrongUse { get; } = new("wrong-use", ExitCode.WrongUse, "Check the command and its arguments.");
    public static Problem NoProduct { get; } = new("no-such-product", ExitCode.NotFound, "No matching product.");
    public static Problem NoVersion { get; } = new("no-such-version", ExitCode.NotFound, "No such version.");
    public static Problem Stopped { get; } = new("stopped", ExitCode.Stopped, "Stopped.");
    public static Problem NotDownloaded { get; } = new("not-downloaded", ExitCode.NoNetwork, "The file isn't on this computer yet, and vapor is offline.");
    public static Problem Unreachable { get; } = new("unreachable", ExitCode.NoNetwork, "The server can't be reached.");
    public static Problem DownloadMissing { get; } = new("download-missing", ExitCode.Failed, "The server doesn't give the file.");
    public static Problem UnsafeAddress { get; } = new("unsafe-address", ExitCode.Refused, "The download leads to an address that isn't safe.");
    public static Problem WrongSize { get; } = new("wrong-size", ExitCode.Refused, "The download doesn't have the size the catalog names.");
    public static Problem HashMismatch { get; } = new("hash-mismatch", ExitCode.Refused, "The download isn't the file the catalog describes.");
    public static Problem BadArchive { get; } = new("bad-archive", ExitCode.Refused, "The archive is damaged or unsafe.");
    public static Problem MissingProgram { get; } = new("missing-program", ExitCode.Refused, "The archive doesn't have a program that the catalog names.");
    public static Problem KeptFolderInside { get; } = new("kept-folder-inside", ExitCode.Refused, "The archive has a folder that belongs to the person.");
    public static Problem Disk { get; } = new("disk", ExitCode.Failed, "A file can't be written or read.");
    public static Problem IsLibrary { get; } = new("is-library", ExitCode.WrongUse, "A library is added to a project and not installed.");
    public static Problem KindNotYet { get; } = new("kind-not-supported", ExitCode.WrongUse, "This vapor can't install this kind of product yet.");
    public static Problem NotInstalled { get; } = new("not-installed", ExitCode.NotFound, "It isn't installed.");
    public static Problem NoPrevious { get; } = new("no-previous", ExitCode.NotFound, "There is no version to go back to.");
    public static Problem NoDownload { get; } = new("no-download", ExitCode.NotFound, "There is no version for this computer.");
    public static Problem Pulled { get; } = new("pulled", ExitCode.Refused, "This version was pulled.");
    public static Problem HashChanged { get; } = new("hash-changed", ExitCode.Refused, "The catalog now names another file for the version you have. A published version never changes, so be careful.");
    public static Problem ReservedCommand { get; } = new("reserved-command", ExitCode.Refused, "Only vapor itself may have the commands vapor and vaporsoft.");
    public static Problem CommandTaken { get; } = new("command-taken", ExitCode.NoAnswer, "Another program already has this command. --allow-clash installs it anyway.");
    public static Problem CommandInTheWay { get; } = new("command-in-the-way", ExitCode.Failed, "A file that vapor didn't make is where the command has to go. vapor never replaces it.");
    public static Problem NoLauncher { get; } = new("no-launcher", ExitCode.Failed, "vapor-launcher.exe has to be beside vapor.exe.");
    public static Problem NoSpace { get; } = new("no-space", ExitCode.Failed, "There isn't enough space on the disk.");
    public static Problem Busy { get; } = new("busy", ExitCode.Busy, "Another vapor is still working.");
    public static Problem InUse { get; } = new("in-use", ExitCode.Busy, "A program of this product is open. Close it and try again.");
    public static Problem Changed { get; } = new("changed", ExitCode.Busy, "Another vapor changed something in the meantime. Try again.");
    public static Problem DamagedRecord { get; } = new("damaged-record", ExitCode.Failed, "The note of what is installed is damaged.");
    public static Problem Unfinished { get; } = new("unfinished", ExitCode.Failed, "It is installed, but a command or shortcut could not be made. Run the same line again.");
    public static Problem NotConfirmed { get; } = new("not-confirmed", ExitCode.NoAnswer, "It needs a yes, and got none. --yes gives it.");
    public static Problem OthersInstalled { get; } = new("others-installed", ExitCode.Failed, "Other products are still installed, and vapor goes last.");
    public static Problem NotNative { get; } = new("not-native", ExitCode.Failed, "setup needs vapor as one native file, as a release or dotnet publish makes it.");
    public static Problem PurgeFailed { get; } = new("purge-failed", ExitCode.Failed, "It is removed, but what it kept could not all be deleted. Run the same line again.");
    public static Problem Bug { get; } = new("bug", ExitCode.Failed, "Something went wrong inside vapor.");
}
