using LotrTactics.Core.Items;

namespace LotrTactics.Core.Factions;

/// <summary>
/// A people or power (design §5). Its members share its beliefs (design §6). A character is in at most one faction,
/// and a character in none is factionless. <paramref name="Members"/> holds character ids.
/// </summary>
public sealed record Faction(string Id, string Name, IReadOnlyList<string> Members)
{
    /// <summary>How far the faction leans towards good or evil, which puts its members on a side (<see cref="Dispositions"/>).</summary>
    public int Disposition { get; init; }

    /// <summary>The side the faction is on, from its disposition.</summary>
    public Side Side => Dispositions.SideOf(Disposition);

    /// <summary>
    /// Who the faction believes holds which item when a run starts, besides what its own members hold, which it always
    /// knows. Each item is listed once. Like any belief, these may be false.
    /// </summary>
    public IReadOnlyList<ItemHolding> BelievedHolders { get; init; } = [];
}
