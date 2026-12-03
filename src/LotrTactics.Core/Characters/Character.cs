using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Characters;

/// <summary>A named individual, with the weighted goals they strive for (design §7) and their ratings (design §5).</summary>
public sealed record Character(string Id, string Name, IReadOnlyList<Goal> Goals, Ratings Ratings)
{
    /// <summary>The will and hope the character starts a run with (design §5). A run drains and restores them.</summary>
    public Pools Pools { get; init; } = Pools.Full;

    /// <summary>How much the character weighs danger against their goals when choosing a way.</summary>
    public Caution Caution { get; init; } = Caution.None;

    /// <summary>The routes the character leans towards or away from, each listed once.</summary>
    public IReadOnlyList<RoutePreference> RoutePreferences { get; init; } = [];

    /// <summary>
    /// How far a factionless character leans toward each side, which puts them on a side. A character in a faction shares
    /// the faction's dispositions instead, and has none here.
    /// </summary>
    public Dispositions Dispositions { get; init; } = Dispositions.None;

    /// <summary>
    /// The id of the character who dominates this one when a run starts (design §5), at the same place and on another
    /// side, or null if no one does. A dominated character starts the run subdued, held by their dominator.
    /// </summary>
    public string? DominatedBy { get; init; }
}

/// <summary>
/// Characters travelling together as one (design §5). Every character who is not killed is in exactly one company, so
/// a character travelling alone is a company of one, and a subdued character travels with the company holding them.
/// <paramref name="Members"/> holds character ids.
/// </summary>
public sealed record Company(string Id, string Name, IReadOnlyList<string> Members, Position Position)
{
    /// <summary>Whether <paramref name="character"/> is one of the company's members.</summary>
    public bool Has(string character) => Members.Contains(character, StringComparer.Ordinal);
}
