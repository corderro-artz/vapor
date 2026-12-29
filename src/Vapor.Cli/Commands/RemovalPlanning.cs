using Vapor.Core;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Machine.Kinds;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Commands;

/// <summary>Finds what the person named and what there is of it to remove. It changes nothing.</summary>
/// <param name="session">This run.</param>
/// <param name="remover">What there is to remove.</param>
/// <param name="asked">Everything that was named, which matters for vapor itself.</param>
internal sealed class RemovalPlanning(Session session, AppRemover remover, IReadOnlyList<string> asked)
{
    /// <summary>Every product that is or was on this computer.</summary>
    internal IReadOnlyList<string> Known { get; } = remover.Known();

    /// <summary>The catalog, if it had to be read.</summary>
    internal CatalogSnapshot? Snapshot { get; private set; }

    /// <summary>What is here needs no catalog. It is only read for a name that nothing here has.</summary>
    internal async Task<Removal> PlanAsync(string name, CancellationToken stop)
    {
        if (name.Contains('@', StringComparison.Ordinal))
            return new(name) { Problem = Problem.WrongUse with { Detail = "A removal takes the name without a version." } };
        if (Names.Match(name, Known) is { } here) return Look(here);
        if (Snapshot is null && await session.CatalogAsync(Source.Glance, stop).ConfigureAwait(false) is CatalogSnapshot read) Snapshot = read;
        if (Snapshot is null || Names.Find(Snapshot.Catalog, name) is not Found found) return new(name) { Problem = Problem.NoProduct };
        var removal = new Removal($"{Snapshot.Catalog.Name}/{found.Product.Id}") { Kind = found.Product.Kind };
        return RemoveRules.Refusal(found.Product) is { } no ? removal with { Problem = no } : removal with { There = new(null, null) };
    }

    private Removal Look(string name)
    {
        var (source, id) = Split(name);
        var removal = new Removal(name) { Kind = Kind.App };
        var staying = remover.Others().Where(other => !asked.Any(name => Names.Match(name, [other]) is not null)).ToArray();
        if (name == "vaporsoft/vapor" && staying.Length != 0) return removal with { Problem = AppRemover.StillThere(remover.Others()) };
        return remover.Look(source, id) switch
        {
            Removable there => removal with { There = there },
            Problem problem => removal with { Problem = Absent.Explain(problem, id) },
        };
    }

    /// <summary>The two parts of a name that <see cref="Known"/> has.</summary>
    internal static (string Source, ProductId Id) Split(string name)
    {
        var parts = name.Split('/', 2);
        return (parts[0], ProductId.Parse(parts[1])!.Value);
    }
}
