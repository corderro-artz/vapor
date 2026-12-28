using System.Net;
using System.Net.Http.Headers;
using Vapor.Core;
using Vapor.Core.Catalog;

namespace Vapor.Machine.Sources;

public sealed record CatalogSnapshot(Catalog Catalog, TimeSpan? Age = null, Problem? Warning = null);

public sealed class Source(HttpClient http, string cacheFolder, TimeProvider clock)
{
    public const string DefaultAddress = "https://github.com/vaporsoft-dev/vapor-catalog/archive/HEAD.tar.gz";

    private static readonly TimeSpan s_longest = TimeSpan.FromSeconds(30);

    /// <summary>For a command that only shows something. It must never feel slow.</summary>
    public static TimeSpan Glance { get; } = TimeSpan.FromSeconds(5);

    /// <summary>For a command that needs today's catalog.</summary>
    public static TimeSpan Patient => s_longest;

    public static HttpClient CreateClient() => new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseDefaultCredentials = false,
    });

    /// <param name="location">A folder or an address, or null for the vaporsoft catalog.</param>
    /// <param name="offline">Use only what is on the computer.</param>
    /// <param name="patience">How long to wait for the server when there is a saved copy to use instead.</param>
    /// <param name="stop">Stops waiting.</param>
    public async Task<Answer<CatalogSnapshot>> ReadAsync(string? location, bool offline, TimeSpan patience, CancellationToken stop)
    {
        if (location is not null && Directory.Exists(location)) return LocalCatalog.Read(location);
        if (location is not null && !location.Contains("://", StringComparison.Ordinal)) return Problem.MissingCatalog;
        if (!Uri.TryCreate(location ?? DefaultAddress, UriKind.Absolute, out var address) || !Transport.Allowed(address))
            return Problem.InvalidAddress;
        return await ReadAsync(address, offline, patience, stop).ConfigureAwait(false);
    }

    private async Task<Answer<CatalogSnapshot>> ReadAsync(Uri address, bool offline, TimeSpan patience, CancellationToken stop)
    {
        var cache = new Cache(cacheFolder, address);
        var saved = cache.Load();
        if (offline) return saved is null ? Problem.Offline : Cached(saved);
        return await OnlineAsync(address, cache, saved, saved is null ? s_longest : patience, stop).ConfigureAwait(false);
    }

    private async Task<Answer<CatalogSnapshot>> OnlineAsync(Uri address, Cache cache, Saved? saved, TimeSpan patience,
        CancellationToken stop)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
            timeout.CancelAfter(patience);
            return await FetchAsync(address, cache, saved, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception error) when ((error is HttpRequestException or IOException or OperationCanceledException)
            && !stop.IsCancellationRequested)
        {
            return saved is null ? Problem.Network : Cached(saved, Problem.Network);
        }
        catch (Exception error) when (error is InvalidDataException or ArgumentException or FormatException)
        {
            return Problem.InvalidArchive;
        }
    }

    private CatalogSnapshot Cached(Saved saved, Problem? warning = null) =>
        new(saved.Catalog, clock.GetUtcNow() - saved.Checked, warning);

    private async Task<Answer<CatalogSnapshot>> FetchAsync(Uri address, Cache cache, Saved? saved, CancellationToken stop)
    {
        using var response = await Transport.RequestAsync(http, address, headers =>
        {
            if (EntityTagHeaderValue.TryParse(saved?.Tag, out var tag)) headers.IfNoneMatch.Add(tag);
        }, stop).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotModified && saved is not null)
            return Save(cache, saved with { Checked = clock.GetUtcNow() });
        if (response.StatusCode != HttpStatusCode.OK)
            return saved is null ? Problem.Network : Cached(saved, Problem.Network);

        var bytes = await Transport.DownloadAsync(response, stop).ConfigureAwait(false);
        var result = CatalogReader.Read(Archive.Read(bytes));
        return result switch
        {
            Problem problem => problem,
            Catalog catalog => Save(cache, new(clock.GetUtcNow(), response.Headers.ETag?.ToString() ?? "", bytes, catalog)),
        };
    }

    private static CatalogSnapshot Save(Cache cache, Saved saved)
    {
        try
        {
            cache.Save(saved);
            return new(saved.Catalog);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new(saved.Catalog, Warning: Problem.CacheWrite);
        }
    }
}
