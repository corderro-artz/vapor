using System.Text.Json;

namespace Vapor.EndToEnd;

/// <summary>An empty home for vapor, with a catalog in a folder and downloads that are already there.</summary>
internal sealed class Home : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("vapor home ");

    internal string Path => System.IO.Path.Combine(_root.FullName, "home");

    internal string Catalog => System.IO.Path.Combine(_root.FullName, "catalog");

    /// <summary>With the whole file in the cache, vapor installs offline. It still checks the size and the hash.</summary>
    internal void Fill(Shop shop)
    {
        shop.WriteCatalog(Catalog);
        Directory.CreateDirectory(At("cache"));
        foreach (var archive in shop.Files.Values) File.WriteAllBytes(At("cache", Shop.Hash(archive) + ".part"), archive);
    }

    internal string At(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    internal string Command(string name) => At("bin", OperatingSystem.IsWindows() ? name + ".exe" : name);

    internal Task<Run> OfflineAsync(params string[] arguments) =>
        VaporProgram.RunAsync(VaporProgram.Start(Catalog, Path, [.. arguments, "--offline"]));

    /// <summary>Runs a command that vapor made, the way a terminal would.</summary>
    internal Task<Run> RunCommandAsync(string name, params string[] arguments)
    {
        var start = VaporProgram.Start(Catalog, Path, arguments);
        start.FileName = Command(name);
        return VaporProgram.RunAsync(start);
    }

    /// <summary>What a run with --json said about its products.</summary>
    internal static JsonElement[] Results(Run run) => [.. JsonElement.Parse(run.Output).GetProperty("results").EnumerateArray()];

    /// <summary>Nothing of a product is there: no record, no version, no command.</summary>
    internal void HasNothingOf(string id)
    {
        Assert.False(File.Exists(At("state", "vaporsoft", id + ".json")));
        Assert.False(Directory.Exists(At("apps", "vaporsoft", id)) && Directory.GetFileSystemEntries(At("apps", "vaporsoft", id)).Length != 0);
        Assert.False(File.Exists(Command(id)));
    }

    public void Dispose()
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                _root.Delete(recursive: true);
                return;
            }
            // Windows lets go of a program's file a moment after the program ends.
            catch (Exception error) when (error is IOException or UnauthorizedAccessException && attempt < 20)
            {
                Thread.Sleep(100);
            }
        }
    }
}
