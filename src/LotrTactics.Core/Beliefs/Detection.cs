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
    /// <param name="lookout">Finds who is in sight.</param>
    public static DaysSightings OneTick(TickContext context, Lookout lookout)
    {
        // Most have no one in sight, and need no looking into.
        var parties = new Party?[context.Companies.Count + context.Armies.Count];
        var learners = new List<string>();
        var sightings = new DaysSightings([], [], []);
        for (int i = 0; i < parties.Length; i++)
        {
            foreach (int inSight in lookout.InSightOf(i))
            {
                var searcher = parties[i] ??= PartyAt(i, context);
                var target = parties[inSight] ??= PartyAt(inSight, context);
                learners.Clear();
                if (searcher.Army is null && target.Army is null)
                {
                    Search(searcher, target, context, learners, sightings);
                }
                else
                {
                    ArmyDetection.Search(searcher, target, context, learners, sightings);
                }
            }
        }

        return sightings;
    }

    /// <summary>The company with the index <paramref name="index"/>, or the army with the index after those of the companies.</summary>
    private static Party PartyAt(int index, TickContext context) =>
        index < context.Companies.Count
            ? new Party(context.Companies[index], context)
            : new Party(context.Armies[index - context.Companies.Count], context);

    /// <summary>The company <paramref name="searcher"/> searches the company <paramref name="target"/>, which is in its sight.</summary>
    /// <param name="learners">An empty list, for the factions that would learn of the other.</param>
    /// <param name="sightings">Takes the sightings made.</param>
    private static void Search(Party searcher, Party target, TickContext context, List<string> learners, DaysSightings sightings)
    {
        for (int i = 0; i < searcher.Factions.Count; i++)
        {
            if (!target.Factions.Contains(searcher.Factions[i]))
            {
                learners.Add(searcher.Factions[i]);
            }
        }

        if (learners.Count == 0)
        {
            return;
        }

        var spotted = target.Company!;
        var key = new DrawKey(Stream, context.Random.KeyOf(searcher.Id), (ulong)context.Tick, context.Random.KeyOf(target.Id));
        if (context.Scenario.ContestCurve.Succeeds(context.Random, key, searcher.Perception, target.Stealth))
        {
            foreach (string learner in learners)
            {
                sightings.Searches.Add(new Sighting(learner, searcher.Id, spotted.Id, spotted.Members, spotted.Position, context.Tick, context.Date));
            }
        }
    }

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
}
