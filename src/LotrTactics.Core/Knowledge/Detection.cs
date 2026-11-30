using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Knowledge;

/// <summary>
/// Detection (design §9): the one place where true positions become beliefs. Each day, every company searches every
/// other company that is at the same place or on the same route, with a contest of its members' best perception
/// against the other's weakest stealth. A success gives a sighting to each of the searcher's factions that the other
/// company has no member in, since a faction already knows where its own characters are. A company with no faction
/// has no one to tell, so it doesn't search.
/// </summary>
/// <remarks>
/// Only characters who act (<see cref="Characters.StateRules.Acts"/>) search, hide and tell their factions: a company's
/// factions are those of its active members. A subdued character held in a company is seen with it, but neither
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
    /// <param name="acts">Whether a character acts; everyone does if null.</param>
    public static List<Sighting> OneTick(
        IReadOnlyList<Company> companies, Scenario scenario, KeyedRandom random, int tick, CalendarDate date, Func<string, bool>? acts = null)
    {
        acts ??= _ => true;
        var sightings = new List<Sighting>();
        foreach (var searcher in companies)
        {
            var searcherFactions = FactionsOf(searcher, scenario, acts);
            foreach (var target in companies)
            {
                if (string.Equals(searcher.Id, target.Id, StringComparison.Ordinal) || !Meet(searcher.Position, target.Position))
                {
                    continue;
                }

                var targetFactions = FactionsOf(target, scenario, acts);
                var learners = searcherFactions.Where(f => !targetFactions.Contains(f, StringComparer.Ordinal)).ToList();
                if (learners.Count == 0)
                {
                    continue;
                }

                var key = new DrawKey(Stream, EntityKey.Of(searcher.Id), (ulong)tick, EntityKey.Of(target.Id));
                if (Contest.Succeeds(random, key, BestPerception(searcher, scenario, acts), WeakestStealth(target, scenario, acts)))
                {
                    sightings.AddRange(learners.Select(f => new Sighting(f, searcher.Id, target.Id, target.Members, target.Position, tick, date)));
                }
            }
        }

        return sightings;
    }

    /// <summary>
    /// The factions <paramref name="company"/>'s members are in, in the scenario's faction order. With
    /// <paramref name="acts"/>, only the members who act count.
    /// </summary>
    public static List<string> FactionsOf(Company company, Scenario scenario, Func<string, bool>? acts = null) =>
        scenario.Factions
            .Where(f => company.Members.Any(m => (acts is null || acts(m)) && f.Members.Contains(m, StringComparer.Ordinal)))
            .Select(f => f.Id)
            .ToList();

    /// <summary>Whether companies at these positions can detect each other: at the same place, or on the same route.</summary>
    private static bool Meet(Position a, Position b) =>
        (a, b) switch
        {
            (AtPlace x, AtPlace y) => string.Equals(x.Place, y.Place, StringComparison.Ordinal),
            (OnRoute x, OnRoute y) => string.Equals(x.Route, y.Route, StringComparison.Ordinal),
            _ => false,
        };

    private static int BestPerception(Company company, Scenario scenario, Func<string, bool> acts) =>
        company.Members.Where(acts).Max(m => scenario.Character(m).Ratings.Perception);

    /// <summary>The weakest stealth among those who act, or among everyone in a company where no one does.</summary>
    private static int WeakestStealth(Company company, Scenario scenario, Func<string, bool> acts)
    {
        var hiding = company.Members.Where(acts).ToList();
        return (hiding.Count > 0 ? hiding : company.Members).Min(m => scenario.Character(m).Ratings.Stealth);
    }
}
