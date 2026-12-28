using Vapor.Core.Catalog;
using Vapor.Tests;

namespace Vapor.Cli.Tests;

internal static class Sample
{
    internal static Catalog Read()
    {
        var root = Repository.PathOf("tests/contract/good");
        var files = Directory.EnumerateFiles(root, "*.json", SearchOption.AllDirectories).ToDictionary(
            p => Path.GetRelativePath(root, p).Replace('\\', '/'), File.ReadAllBytes, StringComparer.Ordinal);
        return CatalogReader.Read(files) is Catalog catalog ? catalog : throw new InvalidDataException();
    }
}
