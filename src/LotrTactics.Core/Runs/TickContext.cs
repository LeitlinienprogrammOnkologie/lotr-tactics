using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;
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
    List<FactionBeliefs> Beliefs,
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
            var leaders = WhereLeadersAre();
            return new DecisionContext(Scenario, Tick, Random, [.. Beliefs], Routes, Work)
            {
                Acts = States.Acts,
                FactionOf = States.FactionOf,
                SideOf = Dispositions.SideOf,
                AreHostile = Dispositions.AreHostile,
                GoalsOf = pulls.Count == 0
                    ? Goals.Of
                    : character => pulls.TryGetValue(character, out var pulled) ? [.. Goals.Of(character), .. pulled] : Goals.Of(character),
                WhereLeaderIs = faction => leaders.GetValueOrDefault(faction),
            };
        }
    }

    /// <summary>
    /// Where the leader of each faction that has one is now, by faction id: at the place their company is at, or making
    /// for the place at the end of the route it is on. A leader in no company, killed this tick, is nowhere.
    /// </summary>
    private Dictionary<string, LeaderWhereabouts> WhereLeadersAre()
    {
        var whereabouts = new Dictionary<string, LeaderWhereabouts>(StringComparer.Ordinal);
        foreach (var faction in Scenario.Factions)
        {
            if (Leaders.Of(faction.Id) is { } leader && Companies.CompanyOf(leader) is { } company)
            {
                whereabouts[faction.Id] = new LeaderWhereabouts(leader, company.Position switch
                {
                    AtPlace at => at.Place,
                    OnRoute on => on.To,
                    _ => throw new NotSupportedException($"A company at a {company.Position.GetType().Name} has no place to make for."),
                });
            }
        }

        return whereabouts;
    }
}
