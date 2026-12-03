using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// Who can see whom at the end of a day (design §9). Two who are at the same place, or on the same route, see each other,
/// and so do one at a place and one on a route from it no more than the scenario's reach out
/// (<see cref="Scenarios.Scenario.DetectionReach"/>). The companies and armies are filed under the place they are at or the
/// route they are on already (<see cref="Spots"/>), so finding whom a searcher can see takes only those near them, however
/// many stand elsewhere. All those at a place see the same, and see it again the next day if no one has come or gone there
/// and no one is on a route from it, so it is only looked for once.
/// </summary>
/// <remarks>
/// A run keeps one. Everyone goes by their index: the companies in their order, then the armies in theirs. An army is seen
/// where it stands as a company would (<see cref="ArmyLists.PositionInTravelDays"/>).
/// </remarks>
/// <param name="work">Counts each one looked at to see whether it is in sight.</param>
internal sealed class Lookout(Map map, decimal reach, CompanyList companies, ArmyList armies, WorkCounter work)
{
    private readonly FromPlace?[] _fromPlaces = new FromPlace?[map.Places.Count];
    private readonly List<int> _fromRoute = [];
    private int _day;

    /// <summary>Begins another day's end: everyone may have moved since the last.</summary>
    public void BeginDay() => _day++;

    /// <summary>
    /// The companies and armies that can be seen from where the one with the index <paramref name="searcher"/> is, in order,
    /// the searcher among them. The list is good until the next call.
    /// </summary>
    public List<int> InSightOf(int searcher)
    {
        int spot = searcher < companies.Count ? companies.Spots.Of(searcher) : armies.Spots.Of(searcher - companies.Count);
        if (spot < map.Places.Count)
        {
            var from = _fromPlaces[spot] ??= new FromPlace();
            if (from.Day != _day)
            {
                LookFrom(spot, from, searcher);
            }

            return from.InSight;
        }

        _fromRoute.Clear();
        AddAt(spot, _fromRoute, searcher);
        var route = map.Routes[spot - map.Places.Count];
        AddAtEnd(route.PlaceA, searcher);
        AddAtEnd(route.PlaceB, searcher);
        _fromRoute.Sort();
        return _fromRoute;
    }

    /// <summary>Makes sure of who is in sight from the place with the index <paramref name="place"/> today.</summary>
    /// <param name="searcher">One who is there, who isn't looked for.</param>
    private void LookFrom(int place, FromPlace from, int searcher)
    {
        bool anyOnTheWays = IsAnyOnTheWaysFrom(place);
        var asOf = (companies.Spots.ChangesAt(place), armies.Spots.ChangesAt(place), companies.Count);
        if (from.Day == 0 || from.WereAnyOnTheWays || anyOnTheWays || from.AsOf != asOf)
        {
            from.InSight.Clear();
            AddAt(place, from.InSight, searcher);
            foreach (var (route, _) in map.WaysFrom(place))
            {
                AddOnWay(companies.Spots, 0, map.SpotOfRoute(route), place, from.InSight);
                AddOnWay(armies.Spots, companies.Count, map.SpotOfRoute(route), place, from.InSight);
            }

            from.InSight.Sort();
            from.WereAnyOnTheWays = anyOnTheWays;
            from.AsOf = asOf;
        }

        from.Day = _day;
    }

    private bool IsAnyOnTheWaysFrom(int place)
    {
        foreach (var (route, _) in map.WaysFrom(place))
        {
            int spot = map.SpotOfRoute(route);
            if (companies.Spots.First(spot) != Spots.NoOne || armies.Spots.First(spot) != Spots.NoOne)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Adds everyone at <paramref name="spot"/>, the place or route where <paramref name="searcher"/> is.</summary>
    private void AddAt(int spot, List<int> inSight, int searcher)
    {
        AddEveryoneIn(companies.Spots, 0);
        AddEveryoneIn(armies.Spots, companies.Count);

        void AddEveryoneIn(Spots spots, int firstIndex)
        {
            for (int i = spots.First(spot); i != Spots.NoOne; i = spots.After(i))
            {
                if (firstIndex + i != searcher)
                {
                    work.CheckedPair();
                }

                inSight.Add(firstIndex + i);
            }
        }
    }

    /// <summary>Adds those filed in <paramref name="spots"/> on the route at <paramref name="spot"/> who are within reach of <paramref name="place"/>.</summary>
    /// <param name="firstIndex">The index of the first one filed there.</param>
    private void AddOnWay(Spots spots, int firstIndex, int spot, int place, List<int> inSight)
    {
        for (int i = spots.First(spot); i != Spots.NoOne; i = spots.After(i))
        {
            work.CheckedPair();
            if (IsWithinReach(map.Places[place].Id, firstIndex + i))
            {
                inSight.Add(firstIndex + i);
            }
        }
    }

    /// <summary>Adds those at <paramref name="end"/>, one of the places the route <paramref name="searcher"/> is on leads to, if it is within reach.</summary>
    private void AddAtEnd(string end, int searcher)
    {
        int place = map.IndexOfPlace(end);
        if (companies.Spots.First(place) == Spots.NoOne && armies.Spots.First(place) == Spots.NoOne)
        {
            return;
        }

        bool isWithinReach = IsWithinReach(end, searcher);
        AddThose(companies.Spots, 0);
        AddThose(armies.Spots, companies.Count);

        void AddThose(Spots spots, int firstIndex)
        {
            for (int i = spots.First(place); i != Spots.NoOne; i = spots.After(i))
            {
                work.CheckedPair();
                if (isWithinReach)
                {
                    _fromRoute.Add(firstIndex + i);
                }
            }
        }
    }

    /// <summary>
    /// Whether the one with the index <paramref name="travelling"/>, on a route from <paramref name="place"/>, is no further
    /// along it than the reach.
    /// </summary>
    private bool IsWithinReach(string place, int travelling)
    {
        var on = (OnRoute)(travelling < companies.Count
            ? companies[travelling].Position
            : armies[travelling - companies.Count].PositionInTravelDays());
        return (string.Equals(on.From, place, StringComparison.Ordinal) ? on.DaysTravelled : map.Route(on.Route).TravelDays - on.DaysTravelled) <= reach;
    }

    /// <summary>Who is in sight from a place, as last looked for.</summary>
    private sealed class FromPlace
    {
        public List<int> InSight { get; } = [];

        /// <summary>The day it was last made sure of, or 0 if it never was.</summary>
        public int Day { get; set; }

        public bool WereAnyOnTheWays { get; set; }

        /// <summary>The changes of who is at the place, companies and armies, and how many companies there were, when it was looked for.</summary>
        public (int Companies, int Armies, int CompanyCount) AsOf { get; set; }
    }
}
