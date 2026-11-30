using LotrTactics.Core.Knowledge;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// Everything a company may go on when it decides on <paramref name="Tick"/>: the scenario, whose map is common
/// knowledge, the run's keyed randomness, and what each faction believes (ADR-0002). It holds no true position of any
/// other company, so a decision can only learn where others are through its faction's beliefs.
/// </summary>
/// <param name="Beliefs">What each faction believes at the start of the tick, in the scenario's faction order.</param>
internal sealed record DecisionContext(Scenario Scenario, int Tick, KeyedRandom Random, IReadOnlyList<FactionBeliefs> Beliefs)
{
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

    /// <summary>What <paramref name="character"/>'s faction believes, or null if they are factionless and believe nothing.</summary>
    public FactionBeliefs? BeliefsOf(string character) =>
        Scenario.FactionOf(character) is { } faction
            ? Beliefs.First(b => string.Equals(b.Faction, faction, StringComparison.Ordinal))
            : null;
}
