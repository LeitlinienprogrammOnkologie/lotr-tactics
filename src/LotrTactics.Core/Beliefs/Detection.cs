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
    /// <param name="parties">What each of them searches for, and how well.</param>
    public static DaysSightings OneTick(TickContext context, Lookout lookout, Parties parties)
    {
        var learners = new List<string>();
        var sightings = new DaysSightings([], [], [], []);
        int count = context.Companies.Count + context.Armies.Count;
        lookout.BeginDay();
        for (int i = 0; i < count; i++)
        {
            // Many have no one in sight but themselves, and need no looking into.
            var inSight = lookout.InSightOf(i);
            if (inSight.Count == 1)
            {
                continue;
            }

            var searcher = parties.At(i);
            foreach (int other in inSight)
            {
                if (other == i)
                {
                    continue;
                }

                var target = parties.At(other);
                learners.Clear();
                if (searcher.IsArmy || target.IsArmy)
                {
                    ArmyDetection.Search(searcher, target, other, context, learners, sightings);
                }
                else if (Search(searcher, target, context.Companies[other], context, learners, sightings))
                {
                    sightings.Detections.Add(new CompanyDetected(searcher.Id, target.Id, i, other));
                }
            }
        }

        return sightings;
    }

    /// <summary>The company <paramref name="searcher"/> searches the company <paramref name="target"/>, which is in its sight.</summary>
    /// <param name="spotted">The company it searches, as it stands.</param>
    /// <param name="learners">An empty list, for the factions that would learn of the other.</param>
    /// <param name="sightings">Takes the sightings made.</param>
    /// <returns>Whether it spotted it, and has someone to tell.</returns>
    private static bool Search(Party searcher, Party target, Company spotted, TickContext context, List<string> learners, DaysSightings sightings)
    {
        foreach (string faction in searcher.Factions)
        {
            if (Array.IndexOf(target.Factions, faction) < 0)
            {
                learners.Add(faction);
            }
        }

        if (learners.Count == 0)
        {
            return false;
        }

        var key = new DrawKey(Stream, searcher.Key, (ulong)context.Tick, target.Key);
        if (!context.Scenario.ContestCurve.Succeeds(context.Random, key, searcher.Perception, target.Stealth))
        {
            return false;
        }

        foreach (string learner in learners)
        {
            sightings.Searches.Add(new Sighting(learner, searcher.Id, spotted.Id, spotted.Members, spotted.Position, context.Tick, context.Date));
        }

        return true;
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
