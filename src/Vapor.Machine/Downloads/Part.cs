using System.Net;
using System.Security.Cryptography;
using Vapor.Core.Catalog;

namespace Vapor.Machine.Downloads;

/// <summary>What is here of one download, and the server's mark for the file it came from.</summary>
internal sealed class Part(string folder, Sha256 hash)
{
    private string TagPath => System.IO.Path.Combine(folder, hash + ".tag");

    internal string Path { get; } = System.IO.Path.Combine(folder, hash + ".part");

    internal long Length => new FileInfo(Path) is { Exists: true } file ? file.Length : 0;

    /// <summary>Without it nobody can tell whether the rest belongs to what is here.</summary>
    internal string? Tag => File.Exists(TagPath) ? File.ReadAllText(TagPath) : null;

    /// <summary>GitHub ignored the header that asks the server to compare the marks, so vapor does it.</summary>
    internal bool IsRest(HttpResponseMessage response, long start) =>
        response.StatusCode == HttpStatusCode.PartialContent && response.Headers.ETag?.ToString() == Tag
        && response.Content.Headers.ContentRange?.From == start;

    /// <summary>Goes on at the end if this is the rest, and starts again if it is the whole file.</summary>
    internal FileStream Open(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.PartialContent)
            return new(Path, FileMode.Append, FileAccess.Write, FileShare.None);

        // The old bytes go before the new mark comes, so that the two never belong to different files.
        Directory.CreateDirectory(folder);
        Delete();
        if (response.Headers.ETag is { IsWeak: false } tag) File.WriteAllText(TagPath, tag.ToString());
        return new(Path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    internal async Task<string> HashAsync(CancellationToken stop)
    {
        await using var file = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(file, stop).ConfigureAwait(false));
    }

    internal void Delete()
    {
        if (!Directory.Exists(folder)) return;
        File.Delete(Path);
        File.Delete(TagPath);
    }
}
