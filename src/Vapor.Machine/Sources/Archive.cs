using System.Formats.Tar;
using System.IO.Compression;
using Vapor.Core.Catalog;
using Vapor.Core.Safety;

namespace Vapor.Machine.Sources;

internal static class Archive
{
    internal const int MaxBytes = 64 * 1024 * 1024;
    internal const int MaxEntries = 20000;

    internal static Dictionary<string, byte[]> Read(byte[] bytes)
    {
        using var compressed = new MemoryStream(bytes, false);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        // Bound the tar stream itself, including headers and padding, before the reader handles metadata.
        using var tar = new MemoryStream();
        var buffer = new byte[81920];
        int count;
        while ((count = gzip.Read(buffer)) != 0)
        {
            if (tar.Length + count > MaxBytes + MaxEntries * 1024) throw new InvalidDataException();
            tar.Write(buffer, 0, count);
        }
        tar.Position = 0;
        return Entries(tar);
    }

    private static Dictionary<string, byte[]> Entries(Stream stream)
    {
        using var reader = new TarReader(stream);
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long remaining = MaxBytes;
        var count = 0;
        while (reader.GetNextEntry() is { } entry)
        {
            remaining -= entry.Length;
            if (remaining < 0 || ++count > MaxEntries) throw new InvalidDataException();
            if (entry.EntryType == TarEntryType.GlobalExtendedAttributes) continue;
            var name = Name(entry);
            if (!names.Add(name)) throw new InvalidDataException();
            if (entry.EntryType == TarEntryType.Directory) continue;
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile))
                throw new InvalidDataException();
            var data = new byte[entry.Length];
            if (data.Length != 0) (entry.DataStream ?? throw new InvalidDataException()).ReadExactly(data);
            files.Add(name, data);
        }
        return SelectFiles(files, names);
    }

    private static string Name(TarEntry entry)
    {
        var name = entry.Name.Replace('\\', '/');
        if (entry.EntryType == TarEntryType.Directory && name.EndsWith('/')) name = name[..^1];
        if (!SafePath.IsRelative(name)) throw new InvalidDataException();
        return name;
    }

    private static Dictionary<string, byte[]> SelectFiles(Dictionary<string, byte[]> files, HashSet<string> names)
    {
        var prefix = "";
        if (!files.ContainsKey("catalog.json"))
        {
            var roots = files.Keys.Where(p => p.EndsWith("/catalog.json", StringComparison.Ordinal)
                && p.Count(c => c == '/') == 1).ToArray();
            if (roots.Length != 1) throw new InvalidDataException();
            prefix = roots[0][..^"catalog.json".Length];
            if (names.Any(name => name != prefix[..^1] && !name.StartsWith(prefix, StringComparison.Ordinal)))
                throw new InvalidDataException();
        }
        return files.Select(p => new KeyValuePair<string, byte[]>(p.Key[prefix.Length..], p.Value))
            .Where(p => p.Key == "catalog.json" || CatalogReader.IsProductFile(p.Key))
            .ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
    }
}
