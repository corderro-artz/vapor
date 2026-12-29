using System.Formats.Tar;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vapor.EndToEnd;

/// <summary>A catalog with made-up products, and their archives. Each product has one version.</summary>
internal sealed class Shop
{
    internal const string Address = "https://127.0.0.1/";

    private static readonly JsonSerializerOptions s_withoutNulls = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private readonly Dictionary<string, byte[]> _catalog = new()
    {
        ["catalog.json"] = Json(new { format = 1, name = "vaporsoft", title = "Made up" }),
    };

    /// <summary>What there is to download, by file name.</summary>
    internal Dictionary<string, byte[]> Files { get; } = [];

    /// <summary>Adds a product. The size and hash are those of the archive, unless the test says otherwise.</summary>
    internal void Add(string id, byte[] archive, string? sha256 = null, long? size = null) => Add(id, "1.0.0", archive,
        new() { [id] = "StandIn" }, new() { [id + " app"] = "StandIn" }, [".settings"], sha256, size);

    /// <summary>vapor as the catalog will list it: two commands for one program.</summary>
    internal void AddVapor(string version, byte[] archive) =>
        Add("vapor", version, archive, new() { ["vapor"] = "vapor", ["vaporsoft"] = "vapor" }, null, null, null, null);

    private void Add(string id, string version, byte[] archive, Dictionary<string, string> commands,
        Dictionary<string, string>? shortcuts, string[]? keep, string? sha256, long? size)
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
        _catalog[$"packages/{id}/{version}.json"] = Json(new
        {
            format = 1,
            version,
            downloads = new Dictionary<string, object>
            {
                [platform] = new { url = Address + file, sha256 = sha256 ?? Hash(archive), size = size ?? archive.Length },
            },
            commands,
            shortcuts,
            keep,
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

    private static byte[] Json<T>(T value) => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, s_withoutNulls));
}
