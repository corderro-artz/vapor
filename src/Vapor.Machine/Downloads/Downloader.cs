using Vapor.Core;
using Vapor.Core.Catalog;

namespace Vapor.Machine.Downloads;

/// <summary>Gets one file, and gives it back only when it has the size and the hash that the catalog names.</summary>
public sealed class Downloader(HttpClient http, string cacheFolder, TimeProvider clock)
{
    /// <summary>How long the server may say nothing. The whole download may take as long as it needs.</summary>
    internal TimeSpan Silence { get; init; } = TimeSpan.FromSeconds(30);

    /// <param name="file">What to get.</param>
    /// <param name="offline">Use the file only if an earlier run already has all of it.</param>
    /// <param name="progress">Told how many bytes are here, those of an earlier run included.</param>
    /// <param name="stop">Leaves what is here, so that the next run goes on from it.</param>
    public async Task<string> FetchAsync(Download file, bool offline, IProgress<long>? progress, CancellationToken stop)
    {
        var part = new Part(cacheFolder, file.Hash);
        if (part.Length != file.Size)
        {
            if (offline) throw new ProblemException(Problem.NotDownloaded);
            var attempt = new Attempt(http, clock, Silence, new(new(file.Url), file.Size, part, progress));
            await Retries.RunAsync(attempt.RunAsync, clock, stop).ConfigureAwait(false);
        }
        var hash = await part.HashAsync(stop).ConfigureAwait(false);
        if (hash == file.Hash.ToString()) return part.Path;
        part.Delete();
        throw new ProblemException(Problem.HashMismatch with { Detail = $"expected  {file.Hash}\nreceived  {hash}" });
    }
}
