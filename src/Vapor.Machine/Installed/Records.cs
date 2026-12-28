using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;

namespace Vapor.Machine.Installed;

/// <summary>The record of one product, or why it can't be used.</summary>
public sealed record Entry(string Source, ProductId Id, Answer<InstalledProduct> Content)
{
    public string FullName => $"{Source}/{Id}";

    public InstalledProduct? Product => Content is InstalledProduct product ? product : null;

    public Problem? Problem => Content is Problem problem ? problem : null;
}

/// <summary>One small file for each installed product, which is the truth about it.</summary>
public sealed class Records(Folders folders)
{
    public IReadOnlyList<Entry> All()
    {
        if (!Directory.Exists(folders.State)) return [];
        return [.. Directory.EnumerateDirectories(folders.State).Order(StringComparer.Ordinal)
            .SelectMany(source => Directory.EnumerateFiles(source, "*.json").Order(StringComparer.Ordinal)
                .Select(file => Find(Path.GetFileName(source), Path.GetFileNameWithoutExtension(file)))).OfType<Entry>()];
    }

    public Entry? Find(string source, ProductId id)
    {
        var path = FileOf(source, id);
        return File.Exists(path) ? new(source, id, Read(path, source, id)) : null;
    }

    private Entry? Find(string source, string id) =>
        ProductId.Parse(source) is not null && ProductId.Parse(id) is { } product ? Find(source, product) : null;

    private Answer<InstalledProduct> Read(string path, string source, ProductId id)
    {
        try
        {
            var answer = RecordFormat.Read(File.ReadAllBytes(path));
            if (answer is not InstalledProduct product) return answer;
            var isThere = product.Source == source && product.Id == id
                && Directory.Exists(folders.Version(source, id, product.Current.Version));
            return isThere ? product : Problem.DamagedRecord;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Problem.Disk with { Detail = error.Message };
        }
    }

    /// <summary>Whoever reads it meanwhile sees the old record or the new one, and never half.</summary>
    internal void Write(InstalledProduct product)
    {
        var path = FileOf(product.Source, product.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var file = File.Create(path + ".new"))
        {
            file.Write(RecordFormat.Write(product));
            file.Flush(flushToDisk: true);
        }
        File.Move(path + ".new", path, overwrite: true);
    }

    /// <summary>From here on the product isn't installed.</summary>
    internal void Delete(string source, ProductId id) => File.Delete(FileOf(source, id));

    /// <summary>One command starts one program, so the older product no longer has it.</summary>
    internal void Drop(string command, string except)
    {
        foreach (var product in All().Select(entry => entry.Product).OfType<InstalledProduct>()
            .Where(product => product.FullName != except && product.Commands.ContainsKey(command)))
            Write(product with { Commands = product.Commands.Where(item => item.Key != command).ToDictionary() });
    }

    private string FileOf(string source, ProductId id) => Path.Combine(folders.State, source, id + ".json");
}
