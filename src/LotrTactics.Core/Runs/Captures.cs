using LotrTactics.Core.Armies;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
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
/// and where an army of the other side stands, passes to that army's faction. A place with no owner passes to the faction
/// of the first army of either side to stand there with no army of the other side. Armies on routes take nothing, a
/// neutral army takes nothing, and a place a neutral faction owns is taken by no one, since neutrals fight no one.
/// </summary>
/// <remarks>
/// Places are settled in map order. Where armies of several factions could take a place, the first army in the order the
/// armies stand takes it for its faction. Nothing is drawn at random.
/// </remarks>
internal static class Captures
{
    /// <summary>Changes the owner of every place an army takes this tick in <paramref name="owners"/>.</summary>
    /// <returns>The captures, in map order.</returns>
    public static List<Capture> OneTick(IReadOnlyList<Army> armies, PlaceOwners owners, Scenario scenario, int tick)
    {
        var captures = new List<Capture>();
        foreach (var place in scenario.Map.Places)
        {
            var present = armies.Where(a => a.Position is AtPlace at && string.Equals(at.Place, place.Id, StringComparison.Ordinal)).ToList();
            if (present.Count == 0)
            {
                continue;
            }

            string? owner = owners.Of(place.Id);
            if (Taker(present, owner, scenario) is { } army)
            {
                owners.Change(place.Id, army.Faction);
                captures.Add(new Capture(place.Id, owner, army.Faction, army.Id, tick));
            }
        }

        return captures;
    }

    /// <summary>
    /// The army in <paramref name="present"/>, the armies at a place, that takes it from <paramref name="owner"/>, or null
    /// if none does.
    /// </summary>
    private static Army? Taker(List<Army> present, string? owner, Scenario scenario)
    {
        bool HasArmyOf(Side side) => present.Exists(a => SideOf(a.Faction, scenario) == side);

        if (owner is null)
        {
            return HasArmyOf(Side.Good) == HasArmyOf(Side.Evil)
                ? null
                : present.First(a => SideOf(a.Faction, scenario) != Side.Neutral);
        }

        var garrison = SideOf(owner, scenario);
        return garrison == Side.Neutral || HasArmyOf(garrison)
            ? null
            : present.Find(a => SideOf(a.Faction, scenario) == garrison.Opposite());
    }

    private static Side SideOf(string faction, Scenario scenario) =>
        Dispositions.SideOf(scenario.Factions.First(f => string.Equals(f.Id, faction, StringComparison.Ordinal)).Disposition);
}
