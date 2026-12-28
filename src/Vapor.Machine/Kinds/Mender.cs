using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Machine.Installed;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Kinds;

/// <summary>The two things that only <c>setup</c> puts right: links to kept folders, and the PATH.</summary>
internal sealed class Mender(Folders folders, ISystem system, IUserPath path)
{
    internal bool IsLinked(InstalledProduct product, SafePath keep) => Directory.Exists(LinkOf(product, keep));

    internal void Link(InstalledProduct product, SafePath keep)
    {
        var (kept, link) = (folders.Kept(product.Source, product.Id, keep), LinkOf(product, keep));
        Directory.CreateDirectory(kept);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        system.LinkFolder(link, kept);
    }

    private string LinkOf(InstalledProduct product, SafePath keep) =>
        Path.GetFullPath(Path.Combine(folders.Version(product.Source, product.Id, product.Current.Version), keep.ToString()));

    /// <returns>The line a person has to add, when vapor doesn't know where.</returns>
    internal string? AddToPath() => path.Has() ? null : path.Add().ByHand;
}
