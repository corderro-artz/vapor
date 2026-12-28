using System.Net;
using System.Net.Http.Headers;
using Vapor.Core;
using Vapor.Core.Catalog;

namespace Vapor.Machine.Sources;

public sealed record CatalogSnapshot(Catalog Catalog, TimeSpan? Age = null, Problem? Warning = null);

public sealed class Source(HttpClient http, string cacheFolder, TimeProvider clock)
{
    public const string DefaultAddress = "https://github.com/vaporsoft-dev/vapor-catalog/archive/HEAD.tar.gz";

    public static HttpClient CreateClient() => new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseDefaultCredentials = false,
    });

    public static string CacheFolder()
    {
        var root = Environment.GetEnvironmentVariable("VAPOR_HOME");
        if (!string.IsNullOrEmpty(root)) return Path.Combine(root, "cache");
        if (OperatingSystem.IsWindows())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "vapor", "cache");

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS()) return Path.Combine(home, "Library", "Caches", "vapor");
        var xdg = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
        return Path.Combine(xdg is not null && Path.IsPathFullyQualified(xdg) ? xdg : Path.Combine(home, ".cache"), "vapor");
    }

    public async Task<Answer<CatalogSnapshot>> ReadAsync(string? location, bool offline, CancellationToken stop)
    {
        if (location is not null && Directory.Exists(location)) return LocalCatalog.Read(location);
        if (location is not null && !location.Contains("://", StringComparison.Ordinal)) return Problem.MissingCatalog;
        if (!Uri.TryCreate(location ?? DefaultAddress, UriKind.Absolute, out var address) || !Transport.Allowed(address))
            return Problem.InvalidAddress;
        var cache = new Cache(cacheFolder, address);
        var saved = cache.Load();
        if (offline) return saved is null ? Problem.Offline : Cached(saved);
        return await OnlineAsync(address, cache, saved, stop).ConfigureAwait(false);
    }

    private async Task<Answer<CatalogSnapshot>> OnlineAsync(Uri address, Cache cache, Saved? saved, CancellationToken stop)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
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
