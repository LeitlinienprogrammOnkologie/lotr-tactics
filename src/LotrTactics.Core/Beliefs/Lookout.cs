using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// A company or an army, as detection sees it: where it stands (<see cref="Runs.ArmyLists.PositionInTravelDays"/>) and the
/// factions it searches for, or whose enemies it hides from. One of <paramref name="Company"/> and <paramref name="Army"/>
/// is null.
/// </summary>
internal sealed record Party(string Id, Position SeenAt, IReadOnlyList<string> Factions, Company? Company, Army? Army);

/// <summary>
/// Who can see whom at the end of a day (design §9): everyone, filed by the place they stand at or the route they are on,
/// so that finding whom a searcher can see takes only those near them, however many stand elsewhere. Two who are at the
/// same place, or on the same route, see each other, and so do one at a place and one on a route from it no more than the
/// scenario's reach out (<see cref="Scenarios.Scenario.DetectionReach"/>).
/// </summary>
/// <remarks>
/// A run keeps one and files everyone anew each day. Those at a place, or on a route, are chained from the first to the
/// last, so filing them takes no list for each.
/// </remarks>
internal sealed class Lookout(Map map, decimal reach)
{
    private const int NoOne = -1;

    private readonly int[] _firstAtPlace = new int[map.Places.Count];
    private readonly int[] _firstOnRoute = new int[map.Routes.Count];
    private readonly List<int> _inSight = [];
    private List<Party> _parties = [];
    private int[] _next = [];

    /// <summary>Files <paramref name="parties"/> where they stand now, in place of whoever was filed before.</summary>
    /// <param name="work">Counts each of them.</param>
    public void File(List<Party> parties, WorkCounter work)
    {
        _parties = parties;
        Array.Fill(_firstAtPlace, NoOne);
        Array.Fill(_firstOnRoute, NoOne);
        if (_next.Length < parties.Count)
        {
            _next = new int[parties.Count];
        }

        // From the last to the first, so that each chain goes in their order.
        for (int i = parties.Count - 1; i >= 0; i--)
        {
            work.LookedAtOne();
            ref int first = ref FirstAt(parties[i].SeenAt);
            _next[i] = first;
            first = i;
        }
    }

    /// <summary>
    /// The parties the one at <paramref name="searcher"/> can see, as their indexes among those filed, in order. The list is
    /// good until the next call.
    /// </summary>
    /// <param name="work">Counts each party looked at to see whether it is in sight.</param>
    public List<int> InSightOf(int searcher, WorkCounter work)
    {
        _inSight.Clear();
        switch (_parties[searcher].SeenAt)
        {
            case AtPlace at:
                int place = map.IndexOfPlace(at.Place);
                LookAlong(_firstAtPlace[place], searcher, work);
                foreach (var (route, _) in map.WaysFrom(place))
                {
                    for (int i = _firstOnRoute[route]; i != NoOne; i = _next[i])
                    {
                        work.CheckedPair();
                        if (DaysFrom(at.Place, (OnRoute)_parties[i].SeenAt) <= reach)
                        {
                            _inSight.Add(i);
                        }
                    }
                }

                break;
            case OnRoute on:
                LookAlong(_firstOnRoute[map.IndexOfRoute(on.Route)], searcher, work);
                LookTo(on.From, on, work);
                LookTo(on.To, on, work);
                break;
        }

        _inSight.Sort();
        return _inSight;
    }

    /// <summary>Looks at everyone where the searcher stands, from <paramref name="first"/> on: all but the searcher are in sight.</summary>
    private void LookAlong(int first, int searcher, WorkCounter work)
    {
        for (int i = first; i != NoOne; i = _next[i])
        {
            if (i != searcher)
            {
                work.CheckedPair();
                _inSight.Add(i);
            }
        }
    }

    /// <summary>Looks from <paramref name="on"/> at those at <paramref name="end"/>, one of the places its route leads to.</summary>
    private void LookTo(string end, OnRoute on, WorkCounter work)
    {
        bool withinReach = DaysFrom(end, on) <= reach;
        for (int i = _firstAtPlace[map.IndexOfPlace(end)]; i != NoOne; i = _next[i])
        {
            work.CheckedPair();
            if (withinReach)
            {
                _inSight.Add(i);
            }
        }
    }

    /// <summary>How many travel days along its route <paramref name="on"/> is from <paramref name="end"/>, one of the places the route leads to.</summary>
    private decimal DaysFrom(string end, OnRoute on) =>
        string.Equals(on.From, end, StringComparison.Ordinal) ? on.DaysTravelled : map.Route(on.Route).TravelDays - on.DaysTravelled;

    /// <summary>The first of those who stand at <paramref name="position"/>'s place or on its route.</summary>
    private ref int FirstAt(Position position)
    {
        switch (position)
        {
            case AtPlace at:
                return ref _firstAtPlace[map.IndexOfPlace(at.Place)];
            case OnRoute on:
                return ref _firstOnRoute[map.IndexOfRoute(on.Route)];
            default:
                throw new NotSupportedException($"No one at a {position.GetType().Name} can be seen yet.");
        }
    }
}
