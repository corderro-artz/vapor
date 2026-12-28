using System.Formats.Tar;
using System.IO.Compression;

namespace Vapor.EndToEnd;

/// <summary>Archives that somebody made to do harm. The native vapor refuses each with code 4 and leaves nothing behind.</summary>
public sealed class HostileTests : IDisposable
{
    private readonly Home _home = new();
    private readonly Shop _shop = new();

    public void Dispose() => _home.Dispose();

    [Theory]
    [InlineData("../evil", "bad-archive")]
    [InlineData("..\\..\\evil", "bad-archive")]
    [InlineData("a/../../evil", "bad-archive")]
    [InlineData("/evil", "bad-archive")]
    [InlineData("C:/evil", "bad-archive")]
    [InlineData("//server/share/evil", "bad-archive")]
    [InlineData("nul", "bad-archive")]
    [InlineData("a:stream", "bad-archive")]
    [InlineData("evil.", "bad-archive")]
    [InlineData("STANDIN.dll", "bad-archive")]
    [InlineData(".settings/evil", "kept-folder-inside")]
    public async Task ABadName(string name, string code)
    {
        _shop.Add("in-zip", Shop.Pack(true, extraZip: zip => zip.CreateEntry(name)));
        _shop.Add("in-tar", Shop.Pack(false, tar => tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name))));
        await RefusedAsync(code, "in-zip", "in-tar");
    }

    [Theory]
    [InlineData(TarEntryType.SymbolicLink)]
    [InlineData(TarEntryType.HardLink)]
    [InlineData(TarEntryType.Fifo)]
    [InlineData(TarEntryType.CharacterDevice)]
    public async Task ALinkOrADevice(TarEntryType type)
    {
        _shop.Add("in-tar", Shop.Pack(false, tar =>
        {
            var entry = new PaxTarEntry(type, "evil");
            if (type is TarEntryType.SymbolicLink or TarEntryType.HardLink) entry.LinkName = "../../../../evil";
            tar.WriteEntry(entry);
        }));
        await RefusedAsync("bad-archive", "in-tar");
    }

    [Fact]
    public async Task ALinkInAZip()
    {
        _shop.Add("in-zip", Shop.Pack(true, extraZip: zip =>
        {
            var entry = zip.CreateEntry("evil");
            entry.ExternalAttributes = unchecked((int)0xA1FF0000);
            using var text = new StreamWriter(entry.Open());
            text.Write("../../../../evil");
        }));
        await RefusedAsync("bad-archive", "in-zip");
    }

    /// <summary>Entries are cheap to write and cost the reader time and space.</summary>
    [Fact]
    public async Task TooManyEntries()
    {
        _shop.Add("in-zip", Shop.Pack(true, extraZip: zip =>
        {
            for (var i = 0; i <= 100_000; i++) zip.CreateEntry($"d{i}/");
        }));
        await RefusedAsync("bad-archive", "in-zip");
    }

    [Fact]
    public async Task NotWhatTheCatalogSays()
    {
        var archive = Shop.Pack(true);
        _shop.Add("no-program", Shop.Pack(true, extraZip: zip => zip.CreateEntry("readme"), empty: true));
        _shop.Add("no-archive", [.. "PK this is no archive"u8]);
        await RefusedAsync("missing-program", "no-program");
        await RefusedAsync("bad-archive", "no-archive");

        // The cache has the right name and the wrong bytes.
        _shop.Add("changed", archive);
        _home.Fill(_shop);
        archive[^1] ^= 1;
        File.WriteAllBytes(_home.At("cache", Shop.Hash([.. archive[..^1], (byte)(archive[^1] ^ 1)]) + ".part"), archive);
        await RefusedAsync("hash-mismatch", fill: false, "changed");
    }

    private Task RefusedAsync(string code, params string[] products) => RefusedAsync(code, true, products);

    private async Task RefusedAsync(string code, bool fill, params string[] products)
    {
        if (fill) _home.Fill(_shop);
        var run = await _home.OfflineAsync(["install", .. products, "--json"]);
        Assert.True(run.Exit == 4, run.Errors + run.Output);
        foreach (var (product, result) in products.Zip(Home.Results(run)))
        {
            Assert.Equal(code, result.GetProperty("error").GetProperty("code").GetString());
            _home.HasNothingOf(product);
        }
        var parent = Path.GetDirectoryName(_home.Path)!;
        Assert.Empty(Directory.GetFileSystemEntries(parent, "*evil*", SearchOption.AllDirectories));
    }
}
