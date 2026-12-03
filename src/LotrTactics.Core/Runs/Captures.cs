using LotrTactics.Core.Armies;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// <paramref name="Place"/> passed from <paramref name="From"/> to <paramref name="To"/> at the end of
/// <paramref name="Tick"/>, taken by <paramref name="Army"/> (design §5, §9). Plain data, so a run's captures can be
/// written out (ADR-0004).
/// </summary>
/// <param name="From">The id of the faction that owned the place before, or null if no one did.</param>
/// <param name="To">The id of the faction that owns the place now: the army's.</param>
/// <param name="Army">The id of the army that took the place.</param>
public sealed record Capture(string Place, string? From, string To, string Army, int Tick);

/// <summary>
/// The one way a place changes owner (spec "Battles"): at the end of a tick, a place whose owner's side has no army there,
/// and where an army of a side hostile to it stands, passes to that army's faction. A place with no owner passes to the
/// faction of the first army there when armies of only one side stand there, so not while allies hold it together. Armies on routes take nothing, a
/// neutral army takes nothing, and a place a neutral faction owns is taken by no one, since neutrals fight no one. Armies
/// and owners are on their factions' sides as they are now, so a place can be taken from a faction that has just joined a
/// side, and an army whose faction has just left one takes nothing. No army takes an edge place (<see cref="Maps.Place.Edge"/>),
/// so one keeps the owner the scenario gives it, or none.
/// </summary>
/// <remarks>
/// Places are settled in map order. Where armies of several factions could take a place, even of several sides hostile to
/// its owner's, the first army in the order the armies stand, which is the scenario's, takes it for its faction. An
/// army of a side allied to the owner's neither takes the place nor keeps it from being taken. Nothing is drawn at random.
/// <para>
/// A run keeps one of these. Where an army could take a place, one has, so a place is looked at again only once an army has
/// come or gone there, or a faction's side or hostility between sides has changed.
/// </para>
/// </remarks>
/// <param name="owners">Who owns each place, which the captures change.</param>
/// <param name="work">Counts the places looked at.</param>
internal sealed class Captures(ArmyList armies, PlaceOwners owners, FactionDispositions sides, Map map, WorkCounter work)
{
    /// <summary>The sides whose armies stood at each place, by its index, when it was last looked at (<see cref="ArmyList.SidesAt(int)"/>).</summary>
    private readonly IReadOnlyList<Side>?[] _lookedAt = new IReadOnlyList<Side>?[map.Places.Count];
    private int _hostilityAsOf;

    /// <summary>Changes the owner of every place an army takes on <paramref name="tick"/>.</summary>
    /// <returns>The captures, in map order.</returns>
    public List<Capture> OneTick(int tick)
    {
        if (_hostilityAsOf != sides.HostilityChanges.Count)
        {
            Array.Clear(_lookedAt);
            _hostilityAsOf = sides.HostilityChanges.Count;
        }

        List<Capture> captures = [];
        foreach (int place in armies.Places)
        {
            var standing = armies.SidesAt(place);
            if (!ReferenceEquals(_lookedAt[place], standing))
            {
                _lookedAt[place] = standing;
                Settle(map.Places[place], standing, captures, tick);
            }
        }

        return captures;
    }

    /// <summary>Changes the owner of <paramref name="place"/>, where armies of the sides <paramref name="standing"/> stand, if one takes it.</summary>
    private void Settle(Place place, IReadOnlyList<Side> standing, List<Capture> captures, int tick)
    {
        work.CheckedPlace();
        if (place.Edge)
        {
            return;
        }

        string? owner = owners.Of(place.Id);
        var garrison = owner is null ? null : sides.SideOf(owner);
        if (SideTaking(standing, garrison, sides) is { } taking)
        {
            var army = armies.At(place.Id).First(a => sides.SideOf(a) == taking);
            owners.Change(place.Id, army.Faction);
            captures.Add(new Capture(place.Id, owner, army.Faction, army.Id, tick));
        }
    }

    /// <summary>
    /// The side out of <paramref name="standing"/>, the sides of the armies at a place in the order of their armies, whose
    /// first army takes it from its owner, on the side <paramref name="garrison"/>, or null if none does. A place no one owns
    /// has no garrison.
    /// </summary>
    private static Side? SideTaking(IReadOnlyList<Side> standing, Side? garrison, FactionDispositions sides)
    {
        if (garrison is null)
        {
            List<Side> declared = [.. standing.Where(s => !s.IsNeutral)];
            return declared.Count == 1 ? declared[0] : null;
        }

        return garrison.IsNeutral || standing.Contains(garrison) ? null : standing.FirstOrDefault(s => sides.AreHostile(s, garrison));
    }
}
