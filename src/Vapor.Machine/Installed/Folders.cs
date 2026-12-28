using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Machine.Installed;

/// <summary>Where everything goes. All of it belongs to the person who runs vapor.</summary>
/// <param name="Root">vapor's own folder, with the programs, the records and the kept folders.</param>
/// <param name="Cache">Downloads and catalogs.</param>
/// <param name="Logs">What each run did.</param>
/// <param name="Commands">Where commands go. On Linux and macOS it is shared with other programs.</param>
/// <param name="Shortcuts">Where shortcuts go. It is shared as well.</param>
public sealed record Folders(string Root, string Cache, string Logs, string Commands, string Shortcuts)
{
    private static StringComparison Same => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>Where Windows keeps the copies of shortcuts that a person pinned.</summary>
    public string Pins { get; init; } = "";

    internal string Apps => Path.Combine(Root, "apps");

    internal string State => Path.Combine(Root, "state");

    internal string Lock => Path.Combine(Root, "lock");

    public static Folders Find()
    {
        if (Environment.GetEnvironmentVariable("VAPOR_HOME") is { Length: > 0 } home) return Under(Path.GetFullPath(home));
        if (OperatingSystem.IsWindows())
        {
            var folders = Under(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "vapor"));
            var pins = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Microsoft", "Internet Explorer", "Quick Launch", "User Pinned");
            return folders with { Shortcuts = Environment.GetFolderPath(Environment.SpecialFolder.Programs), Pins = pins };
        }
        var person = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var commands = Path.Combine(person, ".local", "bin");
        if (OperatingSystem.IsMacOS())
        {
            var library = Path.Combine(person, "Library");
            return new(Path.Combine(library, "Application Support", "vapor"), Path.Combine(library, "Caches", "vapor"),
                Path.Combine(library, "Logs", "vapor"), commands, "");
        }
        var data = Xdg("XDG_DATA_HOME", Path.Combine(person, ".local", "share"));
        return new(Path.Combine(data, "vapor"), Path.Combine(Xdg("XDG_CACHE_HOME", Path.Combine(person, ".cache")), "vapor"),
            Path.Combine(Xdg("XDG_STATE_HOME", Path.Combine(person, ".local", "state")), "vapor"), commands,
            Path.Combine(data, "applications"));
    }

    /// <summary>Everything in one folder, commands and shortcuts too.</summary>
    public static Folders Under(string root) => new(root, Path.Combine(root, "cache"), Path.Combine(root, "logs"),
        Path.Combine(root, "bin"), Path.Combine(root, "shortcuts"))
    { Pins = Path.Combine(root, "pins") };

    // The standard for these says that a relative path has to be ignored.
    private static string Xdg(string name, string otherwise) =>
        Environment.GetEnvironmentVariable(name) is { } path && Path.IsPathFullyQualified(path) ? path : otherwise;

    internal string Product(string source, ProductId id) => Path.Combine(Apps, source, id.ToString());

    internal string Version(string source, ProductId id, SemVersion version) => Path.Combine(Product(source, id), version.ToString());

    internal string Keep => Path.Combine(Root, "keep");

    /// <summary>All that one product keeps, whatever its version.</summary>
    internal string KeptBy(string source, ProductId id) => Path.GetFullPath(Path.Combine(Keep, source, id.ToString()));

    internal string Kept(string source, ProductId id, SafePath folder) =>
        Path.GetFullPath(Path.Combine(KeptBy(source, id), folder.ToString()));

    /// <summary>The full path of a program in the version that is in use.</summary>
    internal string Program(InstalledProduct product, SafePath program) => Program(product, product.Current, program);

    /// <summary>The full path of a program in one of the versions of a product.</summary>
    internal string Program(InstalledProduct product, InstalledVersion version, SafePath program) => Path.GetFullPath(Path.Combine(
        Version(product.Source, product.Id, version.Version), AppContents.File(program, version.Platform)));

    /// <summary>The product that a program belongs to, as source/product, or null if vapor didn't install it.</summary>
    internal string? Owner(string? program)
    {
        if (program is null || !program.StartsWith(Apps + Path.DirectorySeparatorChar, Same)) return null;
        var parts = program[(Apps.Length + 1)..].Split(Path.DirectorySeparatorChar);
        return parts.Length > 2 ? $"{parts[0]}/{parts[1]}" : null;
    }

    internal static bool AreSame(string? one, string? other) => string.Equals(one, other, Same);
}
