using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Harm to the places factions care about (design §8, spec "Events"): at the end of a day, each side that had an army
/// standing at a place a faction cares about, fighting a battle there or capturing it that day moves the faction away
/// from that side by the scenario's harm shift (<see cref="Scenarios.SwayRules.HarmShift"/>), once per side per place.
/// Only a side the faction isn't on harms it: its own side's armies, and neutral ones, don't. So a neutral faction is
/// harmed by both sides, and a faction on a side only by the other, which binds it closer to its own.
/// </summary>
/// <remarks>
/// The day is read as it was settled before the sway phase: the armies where they stand at the end of it, the battles
/// fought (a battle has armies of both sides, so both sides fought there, even one whose armies were destroyed or fled),
/// the captures made, and every faction's side, its own and its armies'. So a faction that harm moves to another side
/// harms the places others care about as that side only from the next day. A faction's harm from all its places is
/// added up and moves it once a day: a battle at a neutral faction's place harms it from both sides, and leaves it where
/// it was. Factions are settled in scenario order, and nothing is drawn.
/// </remarks>
internal static class Harm
{
    /// <summary>How far the day's harm moves each faction it moves, in scenario order.</summary>
    /// <param name="captures">The captures made today.</param>
    public static List<(string Faction, int By)> OneTick(TickContext now, IReadOnlyList<Capture> captures)
    {
        int shift = now.Scenario.Sway.HarmShift;
        var moves = new List<(string Faction, int By)>();
        foreach (var faction in now.Scenario.Factions)
        {
            var own = now.Dispositions.SideOf(faction.Id);
            int by = faction.Cares
                .SelectMany(place => SidesThatHarmed(place, now, captures))
                .Where(side => side != Side.Neutral && side != own)
                .Sum(side => side == Side.Good ? -shift : shift);
            if (by != 0)
            {
                moves.Add((faction.Id, by));
            }
        }

        return moves;
    }

    /// <summary>
    /// The sides that harmed <paramref name="place"/> today, each once, neutral among them if a neutral army stood
    /// there: those with an army standing there at the end of the day, both sides if a battle was fought there, and the
    /// sides of the factions that captured it.
    /// </summary>
    private static IEnumerable<Side> SidesThatHarmed(string place, TickContext now, IReadOnlyList<Capture> captures) =>
        now.Armies.At(place).Select(a => now.Dispositions.SideOf(a.Faction))
            .Concat(now.Battles.IsFoughtAt(place, now.Tick) ? [Side.Good, Side.Evil] : [])
            .Concat(captures.Where(c => string.Equals(c.Place, place, StringComparison.Ordinal)).Select(c => now.Dispositions.SideOf(c.To)))
            .Distinct();
}
