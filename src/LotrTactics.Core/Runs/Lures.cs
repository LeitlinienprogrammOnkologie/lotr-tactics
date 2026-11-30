using LotrTactics.Core.Characters;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Knowledge;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary><paramref name="Character"/> feels an item's lure, which gives them <paramref name="Goal"/>.</summary>
internal sealed record Pull(string Character, AcquireItemGoal Goal);

/// <summary>A character tried to take an item from a companion, and took it with <paramref name="Transfer"/> or failed.</summary>
/// <param name="KnownTo">
/// The factions of the active characters in their company, in the scenario's faction order: those who travel with them
/// see it happen.
/// </param>
internal sealed record TakingAttempt(LureAttempt Attempt, ItemTransfer? Transfer, IReadOnlyList<string> KnownTo);

/// <summary>
/// The lure of items (design §5): characters near an item feel a pull to take it, the item's power against their will,
/// and that pull is a goal to acquire the item in their utility AI (design §7). A companion of its holder in whom the
/// lure wins tries to take it.
/// </summary>
/// <remarks>
/// <para>
/// Each character who acts (<see cref="StateRules.Acts"/>), other than the item's holder, feels each of its lures if
/// their company stands within the lure's range of the holder's, counted in travel days along the map's routes from
/// where each company stands, part way along a route or not. Companions always do. The pull is
/// <see cref="Lure.PullOn"/> their will, and a character who feels none, with a full will, gets no goal. An item whose
/// holder is in no company, being killed, lures no one, and nor does a destroyed item. The lure acts on true positions
/// and wills, as a drain does: it is something the item does, not something anyone decides.
/// </para>
/// <para>
/// Once a day, after encounters and escapes and before the daily item effects, each lured companion of the holder
/// decides whether to try to take the item (<see cref="Attempts"/>). Their utility AI has two actions. Taking the item
/// serves their goals to acquire it, as far as they can expect to win the taking: the weight of those goals times the
/// chance of the contest. Keeping faith serves all their own goals as they stand (<see cref="CharacterGoals"/>: the
/// scenario's, unless an anchor has rewritten them), which taking the item from a companion would set them against. The
/// lure wins when taking scores higher; a tie keeps faith. So a character
/// with no goals of their own tries as soon as they feel a pull, and one with goals only when the pull, discounted by the
/// chance, outweighs them all.
/// </para>
/// <para>
/// The taking is a contest of their prowess against the holder's, drawn from the stream "lure" at (the character's id,
/// the tick, the item's id). Winning it, they take the item by force (<see cref="ItemHolders.Take"/>), so a claim does
/// not stop them. Losing it, the holder keeps the item. Either way they stay in the company.
/// </para>
/// </remarks>
internal static class Lures
{
    private static readonly RandomStream Stream = RandomStream.Named("lure");

    /// <summary>
    /// Settles the day's attempts to take items from companions. Items go in the scenario's order, and the characters
    /// who feel each one's lure in the scenario's order of characters, each deciding and trying in turn against whoever
    /// holds the item by then.
    /// </summary>
    /// <param name="companies">The companies where they stand at the end of the tick.</param>
    /// <param name="items">Who holds each item, which changes as characters take them.</param>
    /// <returns>The attempts, in the order they were made.</returns>
    public static List<TakingAttempt> Attempts(
        Scenario scenario,
        IReadOnlyList<Company> companies,
        CharacterStates states,
        CharacterPools pools,
        ItemHolders items,
        CharacterGoals goals,
        KeyedRandom random,
        int tick)
    {
        var attempts = new List<TakingAttempt>();
        var pulls = Pulls(scenario, companies, states, pools, items);
        foreach (var item in scenario.Items)
        {
            var lured = pulls.Where(p => string.Equals(p.Goal.Item, item.Id, StringComparison.Ordinal)).GroupBy(p => p.Character, StringComparer.Ordinal);
            foreach (var pull in lured)
            {
                string character = pull.Key;
                string holder = items.HolderOf(item.Id);
                var company = CompanyOf(companies, character)!;
                if (string.Equals(character, holder, StringComparison.Ordinal) || !company.Members.Contains(holder, StringComparer.Ordinal))
                {
                    continue;
                }

                int prowess = scenario.Character(character).Ratings.Prowess;
                int holdersProwess = scenario.Character(holder).Ratings.Prowess;
                double taking = pull.Sum(p => p.Goal.Weight) * Contest.Chance(prowess, holdersProwess);
                double keepingFaith = goals.Of(character).Sum(g => g.Weight);
                if (!(taking > keepingFaith))
                {
                    continue;
                }

                var key = new DrawKey(Stream, EntityKey.Of(character), (ulong)tick, EntityKey.Of(item.Id));
                var transfer = Contest.Succeeds(random, key, prowess, holdersProwess) ? items.Take(item.Id, character, tick) : null;
                attempts.Add(new TakingAttempt(
                    new LureAttempt(tick, item.Id, character, holder, Took: transfer is not null),
                    transfer,
                    Detection.FactionsOf(company, scenario, states.Acts)));
            }
        }

        return attempts;
    }

    /// <summary>The pulls the lures of the items put on characters as things stand now.</summary>
    /// <returns>The pulls in the scenario's order of items, then of each item's lures, then of characters.</returns>
    public static List<Pull> Pulls(
        Scenario scenario, IReadOnlyList<Company> companies, CharacterStates states, CharacterPools pools, ItemHolders items)
    {
        var pulls = new List<Pull>();
        foreach (var item in scenario.Items)
        {
            string holder = items.HolderOf(item.Id);
            if (items.IsDestroyed(item.Id) || CompanyOf(companies, holder) is not { } held)
            {
                continue;
            }

            foreach (var lure in item.Effects.OfType<Lure>())
            {
                foreach (string character in scenario.Characters.Select(c => c.Id))
                {
                    double pull = lure.PullOn(pools.Of(character).Will);
                    if (pull <= 0 || string.Equals(character, holder, StringComparison.Ordinal) || !states.Acts(character))
                    {
                        continue;
                    }

                    var company = CompanyOf(companies, character)!;
                    if (string.Equals(company.Id, held.Id, StringComparison.Ordinal)
                        || TravelDays(company.Position, held.Position, scenario.Map) <= lure.Range)
                    {
                        pulls.Add(new Pull(character, new AcquireItemGoal(item.Id, pull)));
                    }
                }
            }
        }

        return pulls;
    }

    private static Company? CompanyOf(IReadOnlyList<Company> companies, string character) =>
        companies.FirstOrDefault(c => c.Members.Contains(character, StringComparer.Ordinal));

    /// <summary>The fewest travel days between two positions along the map's routes, or null if no way joins them.</summary>
    private static decimal? TravelDays(Position from, Position to, Map map)
    {
        decimal? best = from is OnRoute a && to is OnRoute b && string.Equals(a.Route, b.Route, StringComparison.Ordinal)
            ? Math.Abs(DaysFromFirstEnd(a, map) - DaysFromFirstEnd(b, map))
            : null;
        foreach (var (toPlace, toDays) in Ends(to, map))
        {
            var daysTo = map.TravelDaysTo(toPlace);
            foreach (var (fromPlace, fromDays) in Ends(from, map))
            {
                if (daysTo.TryGetValue(fromPlace, out decimal between) && !(best <= fromDays + between + toDays))
                {
                    best = fromDays + between + toDays;
                }
            }
        }

        return best;
    }

    /// <summary>The places a position is at or between, each with the travel days from the position to it.</summary>
    private static List<(string Place, decimal Days)> Ends(Position position, Map map) =>
        position switch
        {
            AtPlace at => [(at.Place, 0)],
            OnRoute on => [(on.From, on.DaysTravelled), (on.To, map.Route(on.Route).TravelDays - on.DaysTravelled)],
            _ => throw new NotSupportedException($"The lure cannot reach across a {position.GetType().Name} yet."),
        };

    /// <summary>How many travel days along its route <paramref name="on"/> is from the route's first end.</summary>
    private static decimal DaysFromFirstEnd(OnRoute on, Map map)
    {
        var route = map.Route(on.Route);
        return string.Equals(on.From, route.PlaceA, StringComparison.Ordinal) ? on.DaysTravelled : route.TravelDays - on.DaysTravelled;
    }
}
