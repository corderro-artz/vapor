namespace Vapor.Core.Versions;

internal static class VersionChoice
{
    // The caller supplies only releases for this platform or program. A pulled installation can go back.
    internal static SemVersion? Choose(IEnumerable<SemVersion> available, IReadOnlyDictionary<SemVersion, string> pulled,
        SemVersion? installed = null, bool includePrereleases = false, SemVersion? exact = null)
    {
        var candidates = available.Where(version => !pulled.ContainsKey(version));
        if (exact is { } requested) return candidates.Contains(requested) ? requested : null;

        if (installed is { } current && !pulled.ContainsKey(current))
        {
            candidates = candidates.Where(version => version > current);
            includePrereleases |= current.IsPrerelease;
        }

        var ordered = candidates.OrderDescending().ToArray();
        if (!includePrereleases)
        {
            foreach (var version in ordered)
            {
                if (!version.IsPrerelease) return version;
            }
        }
        return ordered.Length == 0 ? null : ordered[0];
    }
}
