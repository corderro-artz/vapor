using System.Formats.Tar;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Vapor.EndToEnd;

/// <summary>A catalog with made-up products, and their archives. Each product has one version, 1.0.0.</summary>
internal sealed class Shop
{
    internal const string Address = "https://127.0.0.1/";

    private readonly Dictionary<string, byte[]> _catalog = new()
    {
        ["catalog.json"] = Json(new { format = 1, name = "vaporsoft", title = "Made up" }),
    };

    /// <summary>What there is to download, by file name.</summary>
    internal Dictionary<string, byte[]> Files { get; } = [];

    /// <summary>Adds a product. The size and hash are those of the archive, unless the test says otherwise.</summary>
    internal void Add(string id, byte[] archive, string? sha256 = null, long? size = null)
    {
        // Every gzip file starts with these two bytes.
        var file = id + (archive is [0x1f, 0x8b, ..] ? ".tar.gz" : ".zip");
        Files[file] = archive;
        var system = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
        var platform = $"{system}-{RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()}";
        _catalog[$"packages/{id}/about.json"] = Json(new
        {
            format = 1,
            id,
            kind = "app",
            name = id,
            summary = "A made-up app",
            publisher = "Example",
            license = "MIT",
            repo = "https://github.com/example/" + id,
        });
        _catalog[$"packages/{id}/1.0.0.json"] = Json(new
        {
            format = 1,
            version = "1.0.0",
            downloads = new Dictionary<string, object>
            {
                [platform] = new { url = Address + file, sha256 = sha256 ?? Hash(archive), size = size ?? archive.Length },
            },
            commands = new Dictionary<string, string> { [id] = "StandIn" },
            shortcuts = new Dictionary<string, string> { [id + " app"] = "StandIn" },
            keep = (string[])[".settings"],
        });
    }

    internal static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    /// <summary>The program that stands in for a real one, with whatever a test adds to its archive.</summary>
    internal static byte[] Pack(bool zip, Action<TarWriter>? extraTar = null, Action<ZipArchive>? extraZip = null, bool empty = false)
    {
        var files = empty ? [] : Directory.GetFiles(AppContext.BaseDirectory, "StandIn*").Where(file => !file.EndsWith(".pdb", StringComparison.Ordinal));
        using var stream = new MemoryStream();
        if (zip)
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
            foreach (var file in files) archive.CreateEntryFromFile(file, Path.GetFileName(file));
            extraZip?.Invoke(archive);
        }
        else
        {
            using var gzip = new GZipStream(stream, CompressionLevel.Fastest, leaveOpen: true);
            using var archive = new TarWriter(gzip);
            foreach (var file in files) archive.WriteEntry(file, Path.GetFileName(file));
            extraTar?.Invoke(archive);
        }
        return stream.ToArray();
    }

    /// <summary>As GitHub gives a repository: everything in one folder.</summary>
    internal byte[] CatalogArchive()
    {
        using var stream = new MemoryStream();
        using (var gzip = new GZipStream(stream, CompressionLevel.Fastest, leaveOpen: true))
        using (var archive = new TarWriter(gzip))
        {
            foreach (var (name, bytes) in _catalog)
                archive.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "made-up-main/" + name) { DataStream = new MemoryStream(bytes) });
        }
        return stream.ToArray();
    }

    internal void WriteCatalog(string folder)
    {
        foreach (var (name, bytes) in _catalog)
        {
            var path = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
        }
    }

    private static byte[] Json<T>(T value) => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value));
}
