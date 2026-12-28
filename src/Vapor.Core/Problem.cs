namespace Vapor.Core;

public union Answer<T>(T, Problem) where T : notnull;

public sealed record Problem(string Code, ExitCode Exit, string Message)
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
}
