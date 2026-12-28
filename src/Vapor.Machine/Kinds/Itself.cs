using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine.Installed;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Kinds;

/// <summary>What is different about removing vapor itself.</summary>
internal sealed class Itself(Folders folders, Records records, IUserPath path)
{
    private static readonly EnumerationOptions s_everyFile = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };

    internal static bool Is(string source, ProductId id) => source == SetupRules.Source && id == SetupRules.Vapor;

    internal IReadOnlyList<string> Others() =>
        [.. records.All().Select(entry => entry.FullName).Where(name => name != $"{SetupRules.Source}/{SetupRules.Vapor}")];

    /// <summary>Why vapor stays for now, with the one line that takes everything off.</summary>
    internal static Problem StillThere(IEnumerable<string> others) => Problem.OthersInstalled with
    {
        Detail = $"vapor remove {string.Join(' ', others.Select(name => name[(name.IndexOf('/', StringComparison.Ordinal) + 1)..]))} vapor",
    };

    internal void GoesLast(string source, ProductId id)
    {
        if (Is(source, id) && Others() is { Count: > 0 } others) throw new ProblemException(StillThere(others));
    }

    /// <summary>With vapor go its place on the PATH and its own files, which it is running from.</summary>
    internal void Leave(string source, ProductId id)
    {
        if (!Is(source, id)) return;
        path.Remove();
        var folder = folders.Product(source, id);
        if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.EnumerateFiles(folder, "*", s_everyFile).ToArray()) Leftovers.DeleteRunning(file);
        Leftovers.Delete(folder);
    }
}
