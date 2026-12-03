using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// Detection (design §9): the one place where true positions become beliefs, with <see cref="ArmyDetection"/> for
/// armies. Each day, every company searches every
/// other company that is at the same place or on the same route, or, for a company at a place, on a route from it
/// within the scenario's reach (<see cref="Scenario.DetectionReach"/>), and for a company on a route, at a place it
/// leads to within that reach. The search is a contest of its members' best perception against the other's weakest
/// stealth. So a company can see hunters coming, or going on along the way it meant to take, before they meet. A success gives a sighting to each of the searcher's factions that the other
/// company has no member in, since a faction already knows where its own characters are. A company with no faction
/// has no one to tell, so it doesn't search.
/// </summary>
/// <remarks>
/// Only characters who act (<see cref="Characters.StateRules.Acts"/>) search, hide and tell their factions: a company's
/// factions are those of its active members, each in the faction they are in now, which for a corrupted character is
/// one on the side they switched to (<see cref="CharacterStates.FactionOf"/>). A subdued character held in a company is seen with it, but neither
/// searches, hides nor sends news, so a company with no active members doesn't search, and is as easy to spot as its
/// least stealthy member.
/// </remarks>
/// <remarks>
/// Each contest draws from the "detection" stream at (searcher id, tick, searched company id), with both ids keyed by
/// <see cref="EntityKey"/>, so a draw never depends on the order the scenario lists companies in.
/// </remarks>
internal static class Detection
{
    private static readonly RandomStream Stream = RandomStream.Named("detection");

    /// <summary>
    /// The sightings of one tick, with the companies where they stand at its end. Searchers go in the order of
    /// <paramref name="companies"/>, and so do the companies each one searches. Each sighting is for one faction, and
    /// the sightings of one detection follow each other in the scenario's faction order.
    /// </summary>
    /// <param name="states">Who acts, and the faction each character is in now.</param>
    /// <param name="work">Counts the pairs checked.</param>
    public static List<Sighting> OneTick(
        IReadOnlyList<Company> companies,
        Scenario scenario,
        KeyedRandom random,
        int tick,
        CalendarDate date,
        CharacterStates states,
        WorkCounter work)
    {
        var acts = states.Acts;
        var sightings = new List<Sighting>();
        foreach (var searcher in companies)
        {
            var searcherFactions = FactionsOf(searcher, scenario, states);
            foreach (var target in companies)
            {
                if (string.Equals(searcher.Id, target.Id, StringComparison.Ordinal)
                    || !InSight(searcher.Position, target.Position, scenario.Map, scenario.DetectionReach, work))
                {
                    continue;
                }

                var targetFactions = FactionsOf(target, scenario, states);
                var learners = searcherFactions.Where(f => !targetFactions.Contains(f, StringComparer.Ordinal)).ToList();
                if (learners.Count == 0)
                {
                    continue;
                }

                var key = new DrawKey(Stream, EntityKey.Of(searcher.Id), (ulong)tick, EntityKey.Of(target.Id));
                if (scenario.ContestCurve.Succeeds(random, key, BestPerception(searcher, scenario, acts), WeakestStealth(target, scenario, acts)))
                {
                    sightings.AddRange(learners.Select(f => new Sighting(f, searcher.Id, target.Id, target.Members, target.Position, tick, date)));
                }
            }
        }

        return sightings;
    }

    /// <summary>
    /// The factions <paramref name="company"/>'s members who act are in now (<see cref="CharacterStates.FactionOf"/>), in
    /// the scenario's faction order.
    /// </summary>
    public static List<string> FactionsOf(Company company, Scenario scenario, CharacterStates states) =>
        scenario.InFactionOrder(company.Members.Where(states.Acts).Select(states.FactionOf).OfType<string>());

    /// <summary>
    /// Whether companies at these positions meet, so that they can fall upon each other: they are at the same place, or
    /// on the same route.
    /// </summary>
    public static bool Meet(Position a, Position b) =>
        (a, b) switch
        {
            (AtPlace x, AtPlace y) => string.Equals(x.Place, y.Place, StringComparison.Ordinal),
            (OnRoute x, OnRoute y) => string.Equals(x.Route, y.Route, StringComparison.Ordinal),
            _ => false,
        };

    /// <summary>
    /// Whether companies at these positions can detect each other: they meet, or one stands at a place and the other is
    /// on a route from it, no more than <paramref name="reach"/> travel days out.
    /// </summary>
    /// <param name="work">Counts the pair checked.</param>
    internal static bool InSight(Position a, Position b, Map map, decimal reach, WorkCounter work)
    {
        work.CheckedPair();
        return Meet(a, b)
            || (a, b) switch
            {
                (AtPlace x, OnRoute y) => DaysFrom(x.Place, y, map) <= reach,
                (OnRoute x, AtPlace y) => DaysFrom(y.Place, x, map) <= reach,
                _ => false,
            };
    }

    /// <summary>How many travel days along its route <paramref name="on"/> is from <paramref name="place"/>, or null if the route does not lead there.</summary>
    private static decimal? DaysFrom(string place, OnRoute on, Map map) =>
        string.Equals(on.From, place, StringComparison.Ordinal) ? on.DaysTravelled
        : string.Equals(on.To, place, StringComparison.Ordinal) ? map.Route(on.Route).TravelDays - on.DaysTravelled
        : null;

    internal static int BestPerception(Company company, Scenario scenario, Func<string, bool> acts) =>
        ActingMembers.Best(company, scenario, acts, r => r.Perception);

    /// <summary>The weakest stealth among those who act, or among everyone in a company where no one does.</summary>
    internal static int WeakestStealth(Company company, Scenario scenario, Func<string, bool> acts)
    {
        var hiding = company.Members.Where(acts).ToList();
        return (hiding.Count > 0 ? hiding : company.Members).Min(m => scenario.Character(m).Ratings.Stealth);
    }
}
