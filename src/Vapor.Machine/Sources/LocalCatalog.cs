using Vapor.Core;
using Vapor.Core.Catalog;

namespace Vapor.Machine.Sources;

internal static class LocalCatalog
{
    internal static Answer<CatalogSnapshot> Read(string folder)
    {
        try
        {
            var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            long remaining = Archive.MaxBytes;
            void Add(string key, string path)
            {
                var info = new FileInfo(path);
                if (info.LinkTarget is not null || info.Length > remaining || files.Count >= Archive.MaxEntries)
                    throw new InvalidDataException();
                var data = File.ReadAllBytes(path);
                remaining -= data.Length;
                if (remaining < 0) throw new InvalidDataException();
                files.Add(key, data);
            }
            var header = Path.Combine(folder, "catalog.json");
            if (!File.Exists(header)) return Problem.MissingCatalog;
            Add("catalog.json", header);
            var packages = Path.Combine(folder, "packages");
            if (Directory.Exists(packages))
            {
                foreach (var dir in Directory.EnumerateDirectories(packages))
                {
                    if (new DirectoryInfo(dir).LinkTarget is not null) throw new InvalidDataException();
                    foreach (var file in Directory.EnumerateFiles(dir, "*.json"))
                        Add($"packages/{Path.GetFileName(dir)}/{Path.GetFileName(file)}", file);
                }
            }
            return CatalogReader.Read(files) switch
            {
                Catalog catalog => new CatalogSnapshot(catalog),
                Problem problem => problem,
            };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return Problem.InvalidCatalog;
        }
    }
}
