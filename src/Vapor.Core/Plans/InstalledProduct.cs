using System.Security.Cryptography;
using System.Text;
using Vapor.Core.Catalog;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Plans;

/// <param name="Version">Also the name of its folder.</param>
/// <param name="Hash">The download it came from.</param>
/// <param name="Platform">The build that was taken, which on Windows on Arm can be win-x64.</param>
public sealed record InstalledVersion(SemVersion Version, Sha256 Hash, string Platform);

/// <summary>The version that was in use before, with what vapor made for it, so that going back needs no catalog.</summary>
public sealed record PreviousVersion(InstalledVersion Version, IReadOnlyDictionary<string, SafePath> Commands,
    IReadOnlyDictionary<string, SafePath> Shortcuts, IReadOnlyList<SafePath> Keep);

/// <summary>
/// The record of one product, which is the truth about what is installed. Commands, shortcuts and kept folders are
/// the ones vapor made, so that a removal never has to ask the catalog.
/// </summary>
public sealed record InstalledProduct(string Source, ProductId Id, Kind Kind, InstalledVersion Current,
    PreviousVersion? Previous, SemVersion? Skip, IReadOnlyDictionary<string, SafePath> Commands,
    IReadOnlyDictionary<string, SafePath> Shortcuts, IReadOnlyList<SafePath> Keep)
{
    public string FullName => $"{Source}/{Id}";

    /// <summary>This version, as the one before whatever replaces it.</summary>
    public PreviousVersion AsPrevious() => new(Current, Commands, Shortcuts, Keep);

    /// <summary>
    /// How Windows knows a shortcut's program as the same one in every version. It never changes once released,
    /// because pins in the taskbar hang on it.
    /// </summary>
    public string ShortcutId(string shortcut) =>
        $"vapor.{Source}.{Id}.{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(shortcut)))[..8]}";
}
