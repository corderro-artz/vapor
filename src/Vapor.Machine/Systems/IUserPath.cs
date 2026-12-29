namespace Vapor.Machine.Systems;

/// <summary>What became of a wish to change PATH.</summary>
/// <param name="Changed">Something was written. Terminals that are open don't notice.</param>
/// <param name="ByHand">The line a person has to add, when vapor doesn't know where.</param>
internal readonly record struct PathChange(bool Changed, string? ByHand = null);

/// <summary>Whether a new terminal finds vapor's commands.</summary>
internal interface IUserPath
{
    public bool Has();

    public PathChange Add();

    /// <summary>Takes out only what <see cref="Add"/> put there.</summary>
    public void Remove();
}
