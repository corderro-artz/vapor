using System.Text.Json;
using Vapor.Tests;

namespace Vapor.Core.Tests;

internal static class ContractFiles
{
    internal static string Root => Repository.PathOf("tests/contract");

    public static IEnumerable<(string Folder, string Path, string Expected)> Cases()
    {
        using var list = JsonDocument.Parse(Repository.Read("tests/contract/cases.json"));
        foreach (var item in list.RootElement.EnumerateArray())
            yield return (item.GetProperty("folder").GetString()!, item.GetProperty("path").GetString()!,
                item.GetProperty("vapor").GetString()!);
    }

    internal static Dictionary<string, byte[]> Sample(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(
            path => Path.GetRelativePath(folder, path).Replace('\\', '/'), File.ReadAllBytes, StringComparer.Ordinal);

    internal static Dictionary<string, byte[]> Files(string folder)
    {
        var files = Sample(Path.Combine(Root, "good"));
        foreach (var (path, data) in Sample(Path.Combine(Root, folder)))
        {
            if (path == "remove.txt")
            {
                foreach (var key in System.Text.Encoding.UTF8.GetString(data).Trim().Split('\n'))
                    Assert.True(files.Remove(key));
            }
            else if (path == "rename.txt")
            {
                var names = System.Text.Encoding.UTF8.GetString(data).Trim().Split('\n');
                foreach (var key in files.Keys.Where(k => k.StartsWith(names[0] + "/", StringComparison.Ordinal)).ToArray())
                {
                    files.Add(names[1] + key[names[0].Length..], files[key]);
                    files.Remove(key);
                }
            }
            else files[path] = data;
        }
        return files;
    }
}
