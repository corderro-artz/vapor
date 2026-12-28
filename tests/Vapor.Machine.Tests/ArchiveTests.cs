using System.Formats.Tar;
using System.IO.Compression;
using Vapor.Machine.Sources;
using Vapor.Tests;

namespace Vapor.Machine.Tests;

public sealed class ArchiveTests
{
    internal static byte[] Pack(params string[] paths)
    {
        using var bytes = new MemoryStream();
        using (var gzip = new GZipStream(bytes, CompressionLevel.Fastest, leaveOpen: true))
        using (var writer = new TarWriter(gzip))
        {
            foreach (var path in paths)
            {
                var entry = new PaxTarEntry(TarEntryType.RegularFile, path)
                {
                    DataStream = new MemoryStream(File.ReadAllBytes(Repository.PathOf("tests/contract/good/catalog.json"))),
                };
                writer.WriteEntry(entry);
            }
        }
        return bytes.ToArray();
    }

    [Theory]
    [InlineData("")]
    [InlineData("catalog-main/")]
    public void ReadsOnlyCatalogFiles(string prefix)
    {
        var files = Archive.Read(Pack(prefix + "catalog.json", prefix + "packages/tool/about.json",
            prefix + "README.md", prefix + "tests/contract/good/catalog.json"));
        Assert.Equal(["catalog.json", "packages/tool/about.json"], files.Keys);
    }

    [Theory]
    [InlineData("../escape")]
    [InlineData("a\\..\\b")]
    [InlineData("C:/abc")]
    [InlineData("packages/tool/COM1.json")]
    [InlineData("CATALOG.JSON")]
    [InlineData("catalog.json")]
    public void RejectsUnsafeEntries(string path)
    {
        var bytes = Pack("catalog.json", path);
        Assert.Throws<InvalidDataException>(() => Archive.Read(bytes));
    }

    [Fact]
    public void RejectsTwoRoots() =>
        Assert.Throws<InvalidDataException>(() => Archive.Read(Pack("first/catalog.json", "second/catalog.json")));

    [Theory]
    [InlineData(TarEntryType.SymbolicLink)]
    [InlineData(TarEntryType.HardLink)]
    public void RejectsLinks(TarEntryType type)
    {
        using var bytes = new MemoryStream();
        using (var gzip = new GZipStream(bytes, CompressionLevel.Fastest, leaveOpen: true))
        using (var writer = new TarWriter(gzip))
            writer.WriteEntry(new PaxTarEntry(type, "catalog.json") { LinkName = "target" });
        Assert.Throws<InvalidDataException>(() => Archive.Read(bytes.ToArray()));
    }

    [Fact]
    public void RejectsExcessiveEntries()
    {
        using var bytes = new MemoryStream();
        using (var gzip = new GZipStream(bytes, CompressionLevel.Fastest, leaveOpen: true))
        using (var writer = new TarWriter(gzip, TarEntryFormat.Ustar))
        {
            for (var i = 0; i <= Archive.MaxEntries; i++)
                writer.WriteEntry(new UstarTarEntry(TarEntryType.RegularFile, $"entry-{i}"));
        }
        Assert.Throws<InvalidDataException>(() => Archive.Read(bytes.ToArray()));
    }

    [Fact]
    public void RejectsExcessiveExpansion()
    {
        using var bytes = new MemoryStream();
        using (var gzip = new GZipStream(bytes, CompressionLevel.Fastest, leaveOpen: true))
        using (var writer = new TarWriter(gzip))
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "catalog.json")
            {
                DataStream = new MemoryStream(new byte[Archive.MaxBytes + 1]),
            });
        Assert.Throws<InvalidDataException>(() => Archive.Read(bytes.ToArray()));
    }
}
