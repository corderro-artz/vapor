using System.Security.Cryptography;
using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Machine.Downloads;

namespace Vapor.Machine.Tests;

/// <summary>A file, a server that has it, and an empty folder to put it in.</summary>
public abstract class DownloadCase : IDisposable
{
    protected const string Address = "https://example.com/tool.zip";

    protected static byte[] Content { get; } = RandomNumberGenerator.GetBytes(300_000);

    protected DirectoryInfo Folder { get; } = Directory.CreateTempSubdirectory("vapor-test-");
    private protected PretendServer Server { get; } = new(Content);
    private protected NoWaiting Clock { get; } = new();
    private readonly HttpClient _http;
    protected Downloader Downloader { get; }

    protected DownloadCase()
    {
        _http = new HttpClient(Server);
        Downloader = new(_http, Folder.FullName, Clock);
    }

    public void Dispose()
    {
        _http.Dispose();
        Folder.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }

    protected static Download Named(long? size = null, byte[]? content = null) =>
        new(Address, Sha256.Parse(Convert.ToHexStringLower(SHA256.HashData(content ?? Content)))!.Value, size ?? Content.Length, null);

    protected Task<string> Fetch(Download? file = null, bool offline = false) =>
        Downloader.FetchAsync(file ?? Named(), offline, null, TestContext.Current.CancellationToken);

    protected async Task<Problem> Refused(Download? file = null, bool offline = false) =>
        (await Assert.ThrowsAsync<ProblemException>(() => Fetch(file, offline))).Problem;

    protected static async Task IsTheFile(Task<string> fetched) =>
        Assert.Equal(Content, await File.ReadAllBytesAsync(await fetched, TestContext.Current.CancellationToken));

    /// <summary>
    /// For a server that says nothing more. The limit is short enough for a test to wait for, and long enough that a
    /// busy computer doesn't run into it while the server is still talking.
    /// </summary>
    protected Downloader Impatient() => new(_http, Folder.FullName, Clock) { Silence = TimeSpan.FromSeconds(2) };

    /// <summary>Another run of vapor, on the same folder.</summary>
    protected Downloader Later() => new(_http, Folder.FullName, Clock);

    private protected sealed class Steps(List<long> seen, Action? also = null) : IProgress<long>
    {
        public void Report(long value)
        {
            seen.Add(value);
            also?.Invoke();
        }
    }
}
