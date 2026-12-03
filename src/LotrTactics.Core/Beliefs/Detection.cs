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
    /// The sightings of one tick, with the companies and armies where they stand at its end. Searchers go in the order of
    /// the companies, then of the armies, and so do those each one searches, which are only those in sight
    /// (<see cref="Lookout"/>). Each sighting is for one faction, and the sightings of one detection follow each other in the
    /// scenario's faction order.
    /// </summary>
    /// <param name="lookout">Files everyone where they stand, to find who is in sight.</param>
    public static DaysSightings OneTick(TickContext context, Lookout lookout)
    {
        List<Party> parties = [
            .. context.Companies.Select(c => new Party(c.Id, c.Position, FactionsOf(c, context.Scenario, context.States), c, null)),
            .. context.Armies.Select(a => new Party(a.Id, a.PositionInTravelDays(), [a.Faction], null, a))];
        lookout.File(parties);
        var sightings = new DaysSightings([], [], []);
        for (int i = 0; i < parties.Count; i++)
        {
            foreach (int target in lookout.InSightOf(i, context.Work))
            {
                if (parties[i].Army is null && parties[target].Army is null)
                {
                    Search(parties[i], parties[target], context, sightings);
                }
                else
                {
                    ArmyDetection.Search(parties[i], parties[target], context, sightings);
                }
            }
        }

        return sightings;
    }

    /// <summary>The company <paramref name="searcher"/> searches the company <paramref name="target"/>, which is in its sight.</summary>
    private static void Search(Party searcher, Party target, TickContext context, DaysSightings sightings)
    {
        var learners = searcher.Factions.Where(f => !target.Factions.Contains(f, StringComparer.Ordinal)).ToList();
        if (learners.Count == 0)
        {
            return;
        }

        var (scenario, spotted) = (context.Scenario, target.Company!);
        Func<string, bool> acts = context.States.Acts;
        var key = new DrawKey(Stream, EntityKey.Of(searcher.Id), (ulong)context.Tick, EntityKey.Of(target.Id));
        if (scenario.ContestCurve.Succeeds(context.Random, key, BestPerception(searcher.Company!, scenario, acts), WeakestStealth(spotted, scenario, acts)))
        {
            sightings.Searches.AddRange(
                learners.Select(f => new Sighting(f, searcher.Id, spotted.Id, spotted.Members, spotted.Position, context.Tick, context.Date)));
        }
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

    internal static int BestPerception(Company company, Scenario scenario, Func<string, bool> acts) =>
        ActingMembers.Best(company, scenario, acts, r => r.Perception);

    /// <summary>The weakest stealth among those who act, or among everyone in a company where no one does.</summary>
    internal static int WeakestStealth(Company company, Scenario scenario, Func<string, bool> acts)
    {
        var hiding = company.Members.Where(acts).ToList();
        return (hiding.Count > 0 ? hiding : company.Members).Min(m => scenario.Character(m).Ratings.Stealth);
    }
}
