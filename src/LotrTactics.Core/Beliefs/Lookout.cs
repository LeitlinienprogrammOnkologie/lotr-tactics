using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// Who can see whom at the end of a day (design §9). Two who are at the same place, or on the same route, see each other,
/// and so do one at a place and one on a route from it no more than the scenario's reach out
/// (<see cref="Scenarios.Scenario.DetectionReach"/>). The companies and armies are filed under the place they are at or the
/// route they are on already (<see cref="Spots"/>), so finding whom a searcher can see takes only those near them, however
/// many stand elsewhere.
/// </summary>
/// <remarks>
/// A run keeps one. Everyone goes by their index: the companies in their order, then the armies in theirs. An army is seen
/// where it stands as a company would (<see cref="ArmyLists.PositionInTravelDays"/>).
/// </remarks>
/// <param name="work">Counts each one looked at to see whether it is in sight.</param>
internal sealed class Lookout(Map map, decimal reach, CompanyList companies, ArmyList armies, WorkCounter work)
{
    private readonly List<int> _inSight = [];

    /// <summary>
    /// The companies and armies the one with the index <paramref name="searcher"/> can see, in order. The list is good until
    /// the next call.
    /// </summary>
    public List<int> InSightOf(int searcher)
    {
        _inSight.Clear();
        int spot = searcher < companies.Count ? companies.Spots.Of(searcher) : armies.Spots.Of(searcher - companies.Count);
        LookAround(companies.Spots, 0, spot, searcher);
        LookAround(armies.Spots, companies.Count, spot, searcher);
        if (_inSight.Count > 1)
        {
            _inSight.Sort();
        }

        return _inSight;
    }

    /// <summary>Looks from <paramref name="spot"/>, where the searcher is, at those filed in <paramref name="spots"/>.</summary>
    /// <param name="firstIndex">The index of the first one filed there.</param>
    private void LookAround(Spots spots, int firstIndex, int spot, int searcher)
    {
        for (int i = spots.First(spot); i != Spots.NoOne; i = spots.After(i))
        {
            if (firstIndex + i != searcher)
            {
                work.CheckedPair();
                _inSight.Add(firstIndex + i);
            }
        }

        if (spot < map.Places.Count)
        {
            foreach (var (route, _) in map.WaysFrom(spot))
            {
                for (int i = spots.First(map.SpotOfRoute(route)); i != Spots.NoOne; i = spots.After(i))
                {
                    work.CheckedPair();
                    if (IsWithinReach(map.Places[spot].Id, firstIndex + i))
                    {
                        _inSight.Add(firstIndex + i);
                    }
                }
            }
        }
        else
        {
            var route = map.Routes[spot - map.Places.Count];
            LookTo(route.PlaceA, spots, firstIndex, searcher);
            LookTo(route.PlaceB, spots, firstIndex, searcher);
        }
    }

    /// <summary>Looks from the route the searcher is on at those at <paramref name="end"/>, one of the places it leads to.</summary>
    private void LookTo(string end, Spots spots, int firstIndex, int searcher)
    {
        int first = spots.First(map.IndexOfPlace(end));
        if (first == Spots.NoOne)
        {
            return;
        }

        bool withinReach = IsWithinReach(end, searcher);
        for (int i = first; i != Spots.NoOne; i = spots.After(i))
        {
            work.CheckedPair();
            if (withinReach)
            {
                _inSight.Add(firstIndex + i);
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
}
