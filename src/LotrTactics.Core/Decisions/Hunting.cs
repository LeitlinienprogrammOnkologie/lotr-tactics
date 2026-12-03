using System.Numerics;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// Where a hunt goal (design §7) sends its hunters, worked out only from what their faction believes about the quarry
/// (ADR-0002), never from where the quarry truly is.
/// </summary>
/// <remarks>
/// <para>
/// A fresh sighting, no older than the goal's <see cref="HuntGoal.StaleAfter"/> days, is ridden for: the place the quarry
/// was seen at, or the place it was making for if it was seen on a route.
/// </para>
/// <para>
/// Once the sighting is stale, the hunters search around it. The search area holds every place within a number of travel
/// days of the sighted place: <see cref="HuntGoal.SearchWidening"/> for each day the sighting has been stale. With no
/// sighting at all (or no faction to believe anything), the quarry could be anywhere, so the area is every place the
/// hunters can reach. Each day the hunters pick one place in the area to make for, at random. They decide only at
/// places, so they ride on to the next place and pick again there; picking the place they're at means searching it for
/// the day. Detection (design §9) is what turns a search into a sighting.
/// </para>
/// <para>
/// The pick is a draw on the "search" stream at (the hunting company's id, the tick, the quarry's id). Every member of a
/// company hunting the same quarry makes the same pick, and the pick doesn't depend on anything the hunters can't know.
/// </para>
/// <para>
/// A hunt for an item (<see cref="HuntItemGoal"/>) hunts whoever the hunters' faction believes holds it, in just the
/// same way, and is over while the faction believes one of its own members holds it, or once it learns the item has
/// been destroyed.
/// </para>
/// </remarks>
internal static class Hunting
{
    private static readonly RandomStream Stream = RandomStream.Named("search");

    /// <summary>
    /// The place the company <paramref name="company"/>, standing at <paramref name="place"/>, makes for today in pursuit
    /// of <paramref name="hunt"/>'s quarry. It is <paramref name="place"/> itself when the hunters stay to search there.
    /// </summary>
    /// <param name="belief">Where the hunter's faction believes the quarry is, or null if it has never learned.</param>
    public static string Destination(HuntGoal hunt, PositionBelief? belief, string company, string place, DecisionContext context) =>
        Destination(hunt.Character, hunt.StaleAfter, hunt.SearchWidening, belief, company, place, context);

    /// <summary>
    /// The place the company <paramref name="company"/>, standing at <paramref name="place"/>, makes for today in pursuit
    /// of <paramref name="hunt"/>'s item, as <paramref name="member"/>'s faction sees it. The quarry is whoever the faction
    /// believes holds the item, hunted as a <see cref="HuntGoal"/> for them would be, draws and all. A faction with no
    /// belief about the holder searches every place the hunters can reach, with draws keyed by the item.
    /// </summary>
    /// <returns>
    /// The place, or null if the hunt is over because the faction believes one of its own members holds the item, or
    /// that it has been destroyed.
    /// </returns>
    public static string? Destination(HuntItemGoal hunt, string member, string company, string place, DecisionContext context)
    {
        var beliefs = context.BeliefsOf(member);
        if (beliefs?.BelievesDestroyed(hunt.Item) == true)
        {
            return null;
        }

        if (beliefs?.WhoHolds(hunt.Item) is not { } holder)
        {
            return Destination(hunt.Item, hunt.StaleAfter, hunt.SearchWidening, belief: null, company, place, context);
        }

        return string.Equals(context.FactionOf(holder.Holder), beliefs.Faction, StringComparison.Ordinal)
            ? null
            : Destination(holder.Holder, hunt.StaleAfter, hunt.SearchWidening, beliefs.WhereIs(holder.Holder), company, place, context);
    }

    /// <param name="quarry">The id of the character or item hunted, which keys the search draw.</param>
    private static string Destination(
        string quarry, int staleAfter, double searchWidening, PositionBelief? belief, string company, string place, DecisionContext context)
    {
        if (belief is not null && !belief.IsStaleOn(context.Tick, staleAfter))
        {
            return belief.Place;
        }

        var map = context.Scenario.Map;
        var area = belief is null
            ? map.NearestTo(map.IndexOfPlace(place))
            : Around(map.IndexOfPlace(belief.Place), (belief.AgeOn(context.Tick) - staleAfter) * searchWidening, map, context.Work);
        var key = new DrawKey(Stream, context.Random.KeyOf(company), (ulong)context.Tick, context.Random.KeyOf(quarry));
        int pick = (int)(context.Random.Uniform(key) * area.Length);
        return map.Places[area.Length == map.Places.Count ? pick : InMapOrder(area, pick, map.Places.Count)].Id;
    }

    /// <summary>The places within <paramref name="reach"/> travel days of the one with the index <paramref name="sighting"/>, itself first.</summary>
    private static ReadOnlySpan<int> Around(int sighting, double reach, Map map, WorkCounter work)
    {
        var nearest = map.NearestTo(sighting);
        var days = map.DaysTo(sighting);
        int within = 1;
        int beyond = nearest.Length;
        while (within < beyond)
        {
            work.MeasuredPlace();
            int middle = (within + beyond) / 2;
            if ((double)days.From(nearest[middle])!.Value <= reach)
            {
                within = middle + 1;
            }
            else
            {
                beyond = middle;
            }
        }

        return nearest[..within];
    }

    /// <summary>The place that has <paramref name="before"/> of <paramref name="places"/> before it in the map's order, by its index.</summary>
    /// <param name="count">How many places the map has.</param>
    private static int InMapOrder(ReadOnlySpan<int> places, int before, int count)
    {
        // A bit for each place of the map, set for those among them, so that they need no sorting.
        Span<ulong> among = stackalloc ulong[(count + 63) / 64];
        among.Clear();
        foreach (int place in places)
        {
            among[place / 64] |= 1UL << (place % 64);
        }

        int word = 0;
        while (BitOperations.PopCount(among[word]) is var there && before >= there)
        {
            before -= there;
            word++;
        }

        ulong left = among[word];
        for (; before > 0; before--)
        {
            left &= left - 1;
        }

        return (word * 64) + BitOperations.TrailingZeroCount(left);
    }
}
