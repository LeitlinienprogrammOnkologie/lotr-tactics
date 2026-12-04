using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// Everything a company may go on when it decides on <paramref name="Tick"/>: the scenario, whose map is common
/// knowledge, the run's keyed randomness, and what each faction believes (ADR-0002). It holds no true position of any
/// other company, so a decision can only learn where others are through its faction's beliefs.
/// </summary>
/// <param name="Beliefs">What each faction believes at the start of the tick, in the scenario's faction order.</param>
/// <param name="Routes">What the map's routes cost each character, kept from one decision of the run to the next.</param>
/// <param name="Work">Counts the work deciding takes. No decision reads it.</param>
internal sealed record DecisionContext(
    Scenario Scenario, int Tick, KeyedRandom Random, IReadOnlyList<FactionBeliefs> Beliefs, RoutesWeighed Routes, WorkCounter Work)
{
    /// <summary>Where the goals of the company that is deciding lead (<see cref="CompanyDecisions"/>). Each one clears it first.</summary>
    public List<Aim> Aims { get; } = [];

    /// <summary>
    /// Whether a character acts (<see cref="Characters.StateRules.Acts"/>), as at the start of the tick. Only their goals
    /// count, and a company none of whose members act stays where it is. Everyone acts unless the run says otherwise.
    /// </summary>
    public Func<string, bool> Acts { get; init; } = _ => true;

    /// <summary>
    /// The goals a character strives for, as at the start of the tick: those the scenario gives them, unless the run
    /// says otherwise, as when an anchor has rewritten them.
    /// </summary>
    public Func<string, IReadOnlyList<Goal>> GoalsOf { get; init; } = character => Scenario.Character(character).Goals;

    /// <summary>The characters whom the lure of an item gives goals beside their own, as at the start of the tick.</summary>
    public IReadOnlyCollection<string> Pulled { get; init; } = [];

    /// <summary>
    /// The faction a character is in, as at the start of the tick: the one the scenario puts them in, unless the run says
    /// otherwise, as for a corrupted character, who serves the side they switched to.
    /// </summary>
    public Func<string, string?> FactionOf { get; init; } = character => Scenario.FactionOf(character);

    /// <summary>
    /// The id of the faction that owns a place, as at the start of the tick, or null if no one does. Who owns a place is
    /// open to see, like the map, an exception to deciding on beliefs that ADR-0002's first amendment records. The
    /// scenario's starting owners, unless the run says otherwise, as after a capture.
    /// </summary>
    public Func<string, string?> OwnerOf { get; init; } = place =>
        Scenario.Places.FirstOrDefault(p => string.Equals(p.Place, place, StringComparison.Ordinal))?.Owner;

    /// <summary>
    /// The side a faction is on, as at the start of the tick. Sides are open to see, like owners, another exception to
    /// deciding on beliefs that ADR-0002's first amendment records in its part on sides. The side each faction starts on,
    /// unless the run says otherwise, as after a faction's disposition has moved.
    /// </summary>
    public Func<string, Side> SideOf { get; init; } = faction => Scenario.StartingSideOf(faction);

    /// <summary>
    /// Whether two sides are hostile to each other, as at the start of the tick. Hostility is open to see, as sides are
    /// (ADR-0002's first amendment, ADR-0009). The scenario's, unless the run says otherwise.
    /// </summary>
    public Func<Side, Side, bool> AreHostile { get; init; } = (side, other) => Scenario.Sides.AreHostile(side, other);

    /// <summary>
    /// Who leads a faction and where they are, as at the start of the tick (<see cref="LeaderWhereabouts"/>), or null if
    /// the faction has no leader or the leader is in no company. Where a faction's leader is, is open to its envoys: an
    /// exception to deciding on beliefs, like who owns a place, that ADR-0002's second amendment records. No faction has
    /// a leader unless the run says otherwise.
    /// </summary>
    public Func<string, LeaderWhereabouts?> WhereLeaderIs { get; init; } = _ => null;

    /// <summary>What <paramref name="character"/>'s faction believes, or null if they are factionless and believe nothing.</summary>
    public FactionBeliefs? BeliefsOf(string character) =>
        FactionOf(character) is { } faction ? Beliefs.Of(faction) : null;
}

/// <summary>
/// A faction's leader, <paramref name="Leader"/>, is at <paramref name="Place"/>, or making for it along a route: where the
/// faction's envoys make for (design §8).
/// </summary>
internal sealed record LeaderWhereabouts(string Leader, string Place);
