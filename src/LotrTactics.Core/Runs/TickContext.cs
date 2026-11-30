using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// What the parts of a run's tick work on together: the scenario, the tick and its date, the run's keyed randomness, and
/// the run's companies, character states, item holders, pools, goals and beliefs as they stand, which those parts read
/// and change. <see cref="Decisions.DecisionContext"/> is its counterpart for decisions, which may read only beliefs.
/// </summary>
/// <param name="Companies">The companies where they stand now.</param>
/// <param name="Beliefs">What each faction believes now, in the scenario's faction order.</param>
internal sealed record TickContext(
    Scenario Scenario,
    int Tick,
    CalendarDate Date,
    KeyedRandom Random,
    List<Company> Companies,
    CharacterStates States,
    ItemHolders Items,
    CharacterPools Pools,
    CharacterGoals Goals,
    List<FactionBeliefs> Beliefs);
