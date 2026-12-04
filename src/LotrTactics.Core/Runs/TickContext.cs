using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// What the parts of a run's tick work on together: the scenario, the tick and its date, the run's keyed randomness, and
/// the run's companies, character states, item holders, pools, goals, beliefs, armies, place owners, battles, factions'
/// dispositions and sides, and factions' leaders as they stand, which those parts read
/// and change. <see cref="DecisionContext"/> is its counterpart for decisions, which may read only beliefs.
/// </summary>
/// <param name="Companies">The companies where they stand now.</param>
/// <param name="Beliefs">What each faction believes now, in the scenario's faction order.</param>
/// <param name="Armies">The armies where they stand now.</param>
/// <param name="Owners">Who owns each place now.</param>
/// <param name="Battles">The battles being fought now.</param>
/// <param name="Dispositions">Each faction's disposition and side now.</param>
/// <param name="Leaders">Who leads each faction now.</param>
/// <param name="Routes">What the map's routes cost each character, kept from one decision to the next.</param>
/// <param name="Work">Counts the work the tick takes. No rule reads it.</param>
internal sealed record TickContext(
    Scenario Scenario,
    int Tick,
    CalendarDate Date,
    KeyedRandom Random,
    CompanyList Companies,
    CharacterStates States,
    ItemHolders Items,
    CharacterPools Pools,
    CharacterGoals Goals,
    BeliefList Beliefs,
    ArmyList Armies,
    PlaceOwners Owners,
    Battles Battles,
    FactionDispositions Dispositions,
    FactionLeaders Leaders,
    RoutesWeighed Routes,
    WorkCounter Work)
{
    /// <summary>
    /// What a company may go on when it decides now: the scenario, what each faction believes now, the side each faction
    /// is on now, the goals each character strives for now: their own (<see cref="CharacterGoals"/>), then those the
    /// lures of items give them as things stand (<see cref="Lures.Pulls"/>), and where each faction's leader is now.
    /// </summary>
    public DecisionContext Decisions
    {
        get
        {
            var pulls = Lures.Pulls(this);
            var leaders = Leaders.WhereTheyAre(Companies);
            return Deciding(
                pulls.Count == 0 ? Goals.Of : character => GoalsWith(character, pulls.GetValueOrDefault(character)),
                whereLeaderIs: faction => leaders[Scenario.IndexOfFaction(faction)],
                pulled: pulls.Keys);
        }
    }

    /// <summary>
    /// As <see cref="Decisions"/>, for a company that decides whether to fall upon another it has met
    /// (<see cref="CompanyDecisions.FallsUpon"/>). Few do, so the pull of lures is worked out for those whose goals are asked
    /// for (<see cref="Lures.PullsOn"/>), and no goal to find a faction's leader bears on it, so where they are is left out.
    /// </summary>
    public DecisionContext DecisionsToFallUpon =>
        Deciding(character => GoalsWith(character, Lures.PullsOn(character, this)), whereLeaderIs: _ => null, pulled: []);

    /// <summary>
    /// What a company may go on when it decides now, with the characters' goals that <paramref name="goalsOf"/> gives, where
    /// each faction's leader is as <paramref name="whereLeaderIs"/> says, and those a lure pulls, <paramref name="pulled"/>.
    /// </summary>
    private DecisionContext Deciding(
        Func<string, IReadOnlyList<Goal>> goalsOf, Func<string, LeaderWhereabouts?> whereLeaderIs, IReadOnlyCollection<string> pulled) =>
        new(Scenario, Tick, Random, Beliefs.AsTheyStand, Routes, Work)
        {
            Acts = States.Acts,
            FactionOf = States.FactionOf,
            SideOf = Dispositions.SideOf,
            AreHostile = Dispositions.AreHostile,
            GoalsOf = goalsOf,
            WhereLeaderIs = whereLeaderIs,
            Pulled = pulled,
        };

    /// <summary>The goals <paramref name="character"/> strives for: their own, then <paramref name="pulled"/>, those a lure gives them, if any.</summary>
    private IReadOnlyList<Goal> GoalsWith(string character, List<Goal>? pulled) =>
        pulled is null ? Goals.Of(character) : [.. Goals.Of(character), .. pulled];
}
