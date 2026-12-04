using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Decisions;

/// <summary>
/// How a character weighs a route when choosing a way to a goal (design §4, §7), in travel days: the route's own
/// travel days, times the character's <see cref="RoutePreference"/> for it if they have one, plus what their
/// <see cref="Caution"/> makes of the danger on it.
/// </summary>
/// <remarks>
/// <para>
/// The danger on a route is its own danger times <see cref="Caution.DangerWeight"/>, plus
/// <see cref="Caution.HunterWeight"/> for each hunter believed near it. A hunter is a character of one of the
/// <see cref="Caution.HunterFactions"/> whose position the character's faction holds a sighting of, no more than
/// <see cref="Caution.StaleAfter"/> days old. Older sightings are ignored. A hunter believed at a place is near every
/// route from it; one believed on a route is near that route.
/// </para>
/// <para>
/// Only the character's faction's beliefs are read, never where anyone truly is (ADR-0002). A factionless character
/// believes nothing, so only a route's own danger weighs on them.
/// </para>
/// </remarks>
internal sealed class RouteCosts
{
    private readonly Map _map;
    private readonly WorkCounter _work;
    private readonly RouteWeights? _weights;
    private readonly decimal _hunterWeight;
    private readonly List<(int Spot, int Hunters)> _hunters;
    private readonly Dictionary<int, WaysPastHunters> _ways = [];

    /// <param name="weights">How the routes are weighed without the hunters near them, or null if it is by their travel days alone.</param>
    /// <param name="hunters">How many hunters are believed at each place and on each route where there are any, by its spot (<see cref="Map.SpotOf"/>).</param>
    internal RouteCosts(Map map, WorkCounter work, RouteWeights? weights = null, decimal hunterWeight = 0, List<(int Spot, int Hunters)>? hunters = null)
    {
        _map = map;
        _work = work;
        _weights = weights;
        _hunterWeight = hunterWeight;
        _hunters = hunters ?? [];
    }

    /// <summary>What each route costs <paramref name="character"/> on the tick of <paramref name="context"/>. Never below 0.</summary>
    public static RouteCosts Of(string character, DecisionContext context)
    {
        var who = context.Scenario.Character(character);
        return who.RoutePreferences.Count == 0 && who.Caution is { DangerWeight: 0, HunterWeight: 0 }
            ? context.Routes.TravelDaysAlone
            : context.Routes.WeighedBy(who, context.FactionOf(character), HuntersBelievedNear(who, context));
    }

    /// <summary>What the route with the index <paramref name="route"/> costs, from the place with one index to that with another.</summary>
    public decimal Of(int route, int from, int to)
    {
        if (_weights is null)
        {
            return _map.Routes[route].TravelDays;
        }

        if (_hunters.Count == 0)
        {
            return _weights.Costs[route];
        }

        int near = 0;
        int spot = _map.SpotOfRoute(route);
        foreach (var (at, hunters) in _hunters)
        {
            near += at == spot || at == from || at == to ? hunters : 0;
        }

        return _weights.Costs[route] + (_hunterWeight * near);
    }

    /// <summary>
    /// The least cost of getting to <paramref name="destination"/> from each place: the map's own travel days for a character
    /// who weighs routes by those alone, what the cheapest ways cost all who weigh them alike where no hunters are near, and a
    /// search of the map where hunters are near those ways.
    /// </summary>
    public CostsToPlace To(string destination)
    {
        if (_weights is null)
        {
            return _map.DaysTo(destination);
        }

        int to = _map.IndexOfPlace(destination);
        if (_hunters.Count == 0)
        {
            return new CostsToPlace(_weights.To(to).Costs);
        }

        if (!_ways.TryGetValue(to, out var ways))
        {
            _ways.Add(to, ways = new WaysPastHunters(_weights.To(to), _hunters, () => new CheapestWays(_map, to, Of, _work)));
        }

        return new CostsToPlace(ways);
    }

    /// <summary>Whether these are the costs to someone who counts <paramref name="hunterWeight"/> for each of <paramref name="hunters"/> near a route.</summary>
    public bool AreWith(decimal hunterWeight, List<(int Spot, int Hunters)> hunters) =>
        _hunterWeight == hunterWeight && _hunters.SequenceEqual(hunters);

    /// <summary>How many hunters <paramref name="who"/> believes are at each place and on each route where there are any, in the order of their spots.</summary>
    private static List<(int Spot, int Hunters)> HuntersBelievedNear(Character who, DecisionContext context)
    {
        var caution = who.Caution;
        var near = new List<(int Spot, int Hunters)>();
        if (caution.HunterWeight == 0 || context.BeliefsOf(who.Id) is not { } beliefs)
        {
            return near;
        }

        var known = beliefs.OfCharacters;
        for (int k = 0; k < known.Count; k++)
        {
            var belief = known.Beliefs[k];
            if (belief.IsStaleOn(context.Tick, caution.StaleAfter)
                || context.FactionOf(known.Ids[k]) is not { } faction
                || !caution.HunterFactions.Contains(faction, StringComparer.Ordinal))
            {
                continue;
            }

            int spot = context.Scenario.Map.SpotOf(belief.Position);
            int i = 0;
            while (i < near.Count && near[i].Spot < spot)
            {
                i++;
            }

            if (i < near.Count && near[i].Spot == spot)
            {
                near[i] = (spot, near[i].Hunters + 1);
            }
            else
            {
                near.Insert(i, (spot, 1));
            }
        }

        return near;
    }
}

/// <summary>
/// The cheapest ways to one place with hunters near some routes. Where none are near the way that is cheapest without them, it
/// still is, so the map is searched only for someone whose way they are near.
/// </summary>
/// <param name="search">Begins the search of the map.</param>
internal sealed class WaysPastHunters(UndisturbedWays undisturbed, List<(int Spot, int Hunters)> hunters, Func<CheapestWays> search) : CostsFromPlaces
{
    private CheapestWays? _search;

    public override decimal From(int place) =>
        undisturbed.IsClearOf(hunters, place) ? undisturbed.Costs[place] : (_search ??= search()).From(place);
}

/// <summary>
/// What the routes of a map cost the characters of a run (<see cref="RouteCosts"/>), kept while it lasts with the ways that
/// were searched for: those who weigh the routes alike share them, and so does one who still weighs them as they did. Only a
/// change in which hunters a faction believes are near makes its characters' ways be searched for anew.
/// </summary>
/// <remarks>
/// What follows from the scenario alone is worked out once for all its runs (design §12), never here: the travel days
/// between places (<see cref="Map.DaysTo(int, decimal)"/>), and each route's cost and the cheapest ways while no hunter is
/// near, for all who weigh the routes alike (<see cref="RouteWeights"/>). The costs a run keeps for those, its
/// <see cref="TravelDaysAlone"/> and each weighing's undisturbed costs, hold nothing of their own and only read them. They
/// are made for each run, at no cost, as every <see cref="RouteCosts"/> is with the run's work counter, which only the costs
/// with hunters near count their searches by, so that a run's counts depend on no other run.
/// </remarks>
internal sealed class RoutesWeighed(Scenario scenario, WorkCounter work)
{
    private readonly Dictionary<RouteWeights, Weighing> _weighings = [];

    /// <summary>The costs of a character with no caution or route preferences: each route's travel days.</summary>
    public RouteCosts TravelDaysAlone { get; } = new(scenario.Map, work);

    /// <summary>The costs to <paramref name="who"/>, of <paramref name="faction"/>, who believes <paramref name="hunters"/> are near.</summary>
    public RouteCosts WeighedBy(Character who, string? faction, List<(int Spot, int Hunters)> hunters)
    {
        var weights = scenario.RouteWeightsOf(who.Id);
        if (!_weighings.TryGetValue(weights, out var weighing))
        {
            _weighings.Add(weights, weighing = new Weighing(new RouteCosts(scenario.Map, work, weights), new Dictionary<string, RouteCosts>(StringComparer.Ordinal)));
        }

        if (hunters.Count == 0 || faction is null)
        {
            return weighing.Undisturbed;
        }

        if (!weighing.WithHunters.TryGetValue(faction, out var latest) || !latest.AreWith(who.Caution.HunterWeight, hunters))
        {
            weighing.WithHunters[faction] = latest = new RouteCosts(scenario.Map, work, weights, who.Caution.HunterWeight, hunters);
        }

        return latest;
    }

    /// <summary>What the routes cost all those who weigh them alike.</summary>
    /// <param name="Undisturbed">The costs while no hunters are near.</param>
    /// <param name="WithHunters">By faction, the costs with the hunters its characters last believed near.</param>
    private sealed record Weighing(RouteCosts Undisturbed, Dictionary<string, RouteCosts> WithHunters);
}
