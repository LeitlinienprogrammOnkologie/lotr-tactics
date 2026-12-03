using LotrTactics.Core.Armies;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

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
/// </remarks>
internal static class Captures
{
    /// <summary>Changes the owner of every place an army takes this tick in <paramref name="owners"/>.</summary>
    /// <returns>The captures, in map order.</returns>
    public static List<Capture> OneTick(IReadOnlyList<Army> armies, PlaceOwners owners, FactionDispositions sides, Scenario scenario, int tick)
    {
        var captures = new List<Capture>();
        foreach (var place in scenario.Map.Places)
        {
            if (place.Edge)
            {
                continue;
            }

            var present = armies.At(place.Id).ToList();
            if (present.Count == 0)
            {
                continue;
            }

            string? owner = owners.Of(place.Id);
            if (Taker(present, owner, owners.SideOf(place.Id), sides) is { } army)
            {
                owners.Change(place.Id, army.Faction);
                captures.Add(new Capture(place.Id, owner, army.Faction, army.Id, tick));
            }
        }

        return captures;
    }

    /// <summary>
    /// The army in <paramref name="present"/>, the armies at a place, that takes it from <paramref name="owner"/>, whose
    /// side is <paramref name="garrison"/>, or null if none does.
    /// </summary>
    private static Army? Taker(List<Army> present, string? owner, Side? garrison, FactionDispositions sides)
    {
        bool HasArmyOf(Side side) => present.Exists(a => sides.SideOf(a) == side);

        if (owner is null)
        {
            var standing = sides.Declared.Where(HasArmyOf).ToList();
            return standing.Count == 1 ? present.First(a => sides.SideOf(a) == standing[0]) : null;
        }

        return garrison is not { } held || held.IsNeutral || HasArmyOf(held)
            ? null
            : present.Find(a => sides.AreHostile(sides.SideOf(a), held));
    }
}
