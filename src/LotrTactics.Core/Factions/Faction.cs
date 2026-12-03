using LotrTactics.Core.Items;

namespace LotrTactics.Core.Factions;

/// <summary>
/// A people or power (design §5). Its members share its beliefs (design §6). A character is in at most one faction,
/// and a character in none is factionless. <paramref name="Members"/> holds character ids, in the scenario's order of
/// characters if they name their factions themselves, and otherwise in the order the faction lists them.
/// </summary>
public sealed record Faction(string Id, string Name, IReadOnlyList<string> Members)
{
    /// <summary>
    /// How far the faction leans toward each side when a run starts, which puts its members on a side
    /// (<see cref="Sides.SideAt"/>; <c>Scenario.StartingSideOf</c>). A run can move them, unless the faction is
    /// <see cref="Fixed"/>.
    /// </summary>
    public Dispositions Dispositions { get; init; } = Dispositions.None;

    /// <summary>Whether the faction's disposition is fixed: nothing in a run moves it (design §5).</summary>
    public bool Fixed { get; init; }

    /// <summary>
    /// Who the faction believes holds which item when a run starts, besides what its own members hold, which it always
    /// knows. Each item is listed once. Like any belief, these may be false.
    /// </summary>
    public IReadOnlyList<ItemHolding> BelievedHolders { get; init; } = [];

    /// <summary>
    /// The id of the member who leads the faction when a run starts, or null if it has no leader (design §5). The leader
    /// changes only when they are killed or leave for good (<see cref="LineOfSuccession"/>).
    /// </summary>
    public string? Leader { get; init; }

    /// <summary>
    /// The ids of the members who take over, in order, once the leader is killed or leaves for good: the line of
    /// succession after <see cref="Leader"/>. Empty for a faction with no one after its leader, or with no leader.
    /// </summary>
    public IReadOnlyList<string> LineOfSuccession { get; init; } = [];

    /// <summary>
    /// How hard the faction is to sway (design §8): the rating an envoy's persuasion contests against at its leader's
    /// place when no one of a side hostile to the envoy's is there to argue back. From 1 to 10, like a rating.
    /// </summary>
    public int Resistance { get; init; } = Characters.Ratings.Unrated;

    /// <summary>
    /// The ids of the places the faction cares about, each once: its land, its forests (design §8). Harm to them by a
    /// side it isn't on moves its disposition away from that side. Empty for a faction that cares about no place.
    /// </summary>
    public IReadOnlyList<string> Cares { get; init; } = [];
}
