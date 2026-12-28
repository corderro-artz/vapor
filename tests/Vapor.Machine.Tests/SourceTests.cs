using System.Net;
using Vapor.Core;
using Vapor.Machine.Sources;
using Vapor.Tests;

namespace Vapor.Machine.Tests;

public sealed class SourceTests : IDisposable
{
    private sealed class Clock : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Server : HttpMessageHandler
    {
        internal Queue<HttpResponseMessage> Responses { get; } = new();
        internal List<string?> Tags { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Tags.Add(request.Headers.IfNoneMatch.ToString());
            return Task.FromResult(Responses.Dequeue());
        }
    }

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("vapor-test-");
    private readonly Clock _clock = new();
    private readonly Server _server = new();
    private readonly HttpClient _http;
    private readonly Source _source;

    public SourceTests()
    {
        _http = new HttpClient(_server);
        _source = new Source(_http, _folder.FullName, _clock);
    }

    public void Dispose()
    {
        _http.Dispose();
        _folder.Delete(recursive: true);
    }

    private Task<Answer<CatalogSnapshot>> Read(bool offline = false, string? address = null) =>
        _source.ReadAsync(address, offline, Source.Glance, TestContext.Current.CancellationToken);

    private void Respond()
    {
        var reply = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(ArchiveTests.Pack("repo/catalog.json")),
        };
        reply.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue("\"one\"");
        _server.Responses.Enqueue(reply);
    }

    [Fact]
    public async Task OfflineDoesNotContactServer()
    {
        var result = await Read(offline: true);
        Assert.True(result is Problem p && p == Problem.Offline);
        Assert.Empty(_server.Tags);
    }

    [Fact]
    public async Task LocalFolderWorksOffline()
    {
        var result = await Read(true, Repository.PathOf("tests/contract/good"));
        Assert.True(result is CatalogSnapshot snapshot && snapshot.Catalog.Products.Count == 5);
        Assert.Empty(_server.Tags);
    }

    [Fact]
    public async Task TheTagAndLastCheckSurviveAcrossRuns()
    {
        Respond();
        _server.Responses.Enqueue(new(HttpStatusCode.NotModified));
        _server.Responses.Enqueue(new(HttpStatusCode.ServiceUnavailable));
        Assert.True(await Read() is CatalogSnapshot);
        _clock.Now += TimeSpan.FromHours(2);
        Assert.True(await Read() is CatalogSnapshot);
        _clock.Now += TimeSpan.FromMinutes(10);
        var cached = await Read(offline: true);
        Assert.True(cached is CatalogSnapshot snapshot && snapshot.Age == TimeSpan.FromMinutes(10));
        Assert.True(await Read() is CatalogSnapshot fallback && fallback.Warning == Problem.Network);
        Assert.Equal(["", "\"one\"", "\"one\""], _server.Tags);
        Assert.Single(_folder.GetFiles());
        Assert.True(await Read(true, "https://example.com/other.tar.gz") is Problem);
    }

    [Fact]
    public async Task BadArchiveDoesNotReplaceTheGoodOne()
    {
        Respond();
        _server.Responses.Enqueue(new(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
        Assert.True(await Read() is CatalogSnapshot);
        Assert.True(await Read() is Problem p && p == Problem.InvalidArchive);
        Assert.True(await Read(true) is CatalogSnapshot);
    }

    [Fact]
    public async Task RejectsHttpRedirect()
    {
        var reply = new HttpResponseMessage(HttpStatusCode.Found);
        reply.Headers.Location = new Uri("http://example.com/unsafe.tar.gz");
        _server.Responses.Enqueue(reply);
        Assert.True(await Read() is Problem p && p == Problem.InvalidArchive);
        Assert.Single(_server.Tags);
    }
}
