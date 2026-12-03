using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Harm to the places factions care about (design §8, spec "Events"): at the end of a day, each side that had an army
/// standing at a place a faction cares about, fighting a battle there or capturing it that day moves the faction away
/// from that side by the scenario's harm shift (<see cref="Scenarios.SwayRules.HarmShift"/>), once per side per place.
/// Only a side the faction isn't on harms it: its own side's armies, and neutral ones, don't. So a neutral faction is
/// harmed by every side, and a faction on a side only by the others, even its allies. A move away from a side lowers the
/// faction's disposition toward it and raises it toward every side hostile to it, and leaves the rest alone.
/// </summary>
/// <remarks>
/// The day is read as it was settled before the sway phase: the armies where they stand at the end of it, the sides that
/// fought each battle (every side with an army there and a side hostile to it beside it as the round began, even one whose
/// armies were destroyed or fled, but not an ally of theirs that stood by with no enemy of its own there),
/// the captures made, and every faction's side, its own and its armies'. So a faction that harm moves to another side
/// harms the places others care about as that side only from the next day. A faction's harm from all its places is
/// added up, side by side, and moves it once a day, each disposition clamped once: a battle between two hostile sides at
/// a neutral faction's place harms it from both, and leaves it where it was. Factions are settled in scenario order, and
/// nothing is drawn.
/// <para>
/// A run keeps one of these. On a day with no battle and no capture, what harms a faction follows from who stands at its places,
/// so it is only worked out again if an army has come or gone there since the last such day, or a side or hostility has changed.
/// </para>
/// </remarks>
/// <param name="work">Counts the places looked at.</param>
internal sealed class Harm(Scenario scenario, WorkCounter work)
{
    /// <summary>What harmed each faction on the last day with no battle and no capture that it was worked out for, in scenario order.</summary>
    private readonly Known?[] _known = new Known?[scenario.Factions.Count];

    /// <summary>The places each faction cares about, by their indexes in the map's order, in scenario order.</summary>
    private readonly int[][] _cares =
        [.. scenario.Factions.Select(f => f.Cares.Count == 0 ? [] : f.Cares.Select(scenario.Map.IndexOfPlace).ToArray())];

    /// <summary>How far the day's harm moves each faction it moves, in scenario order.</summary>
    /// <param name="captures">The captures made today.</param>
    public List<(string Faction, Dispositions By)> OneTick(TickContext now, IReadOnlyList<Capture> captures)
    {
        var moves = new List<(string Faction, Dispositions By)>();
        bool isQuiet = captures.Count == 0 && !now.Battles.WereAnyFoughtOn(now.Tick);
        for (int i = 0; i < _cares.Length; i++)
        {
            if (_cares[i].Length == 0)
            {
                continue;
            }

            var faction = scenario.Factions[i];
            Dispositions by;
            if (!isQuiet)
            {
                by = WorkOut(faction, now, captures);
            }
            else if (_known[i] is { } known && known.StillHolds(_cares[i], now))
            {
                by = known.By;
            }
            else
            {
                by = WorkOut(faction, now, captures);
                _known[i] = new Known(by, now.Dispositions.HostilityChanges.Count, Array.ConvertAll(_cares[i], now.Armies.SidesAt));
            }

            if (!by.IsNone)
            {
                moves.Add((faction.Id, by));
            }
        }

        return moves;
    }

    /// <summary>How far the day's harm to the places <paramref name="faction"/> cares about moves it.</summary>
    private Dispositions WorkOut(Faction faction, TickContext now, IReadOnlyList<Capture> captures)
    {
        var own = now.Dispositions.SideOf(faction.Id);
        var by = Dispositions.None;
        List<Side> several = [];
        for (int i = 0; i < faction.Cares.Count; i++)
        {
            work.CheckedPlace();
            var harmed = SidesThatHarmed(faction.Cares[i], now, captures, several);
            for (int j = 0; j < harmed.Count; j++)
            {
                if (!harmed[j].IsNeutral && harmed[j] != own)
                {
                    by = by.Plus(now.Dispositions.Toward(harmed[j], -scenario.Sway.HarmShift));
                }
            }
        }

        return by;
    }

    /// <summary>
    /// The sides that harmed <paramref name="place"/> today, each once, neutral among them if a neutral army stood
    /// there: those with an army standing there at the end of the day, the sides that fought a battle there, and the sides
    /// of the factions that captured it.
    /// </summary>
    /// <param name="several">A list to put them together in.</param>
    private static IReadOnlyList<Side> SidesThatHarmed(string place, TickContext now, IReadOnlyList<Capture> captures, List<Side> several)
    {
        var standing = now.Armies.SidesAt(place);
        var fought = now.Battles.SidesThatFought(place, now.Tick);
        if (captures.Count == 0 && fought.Count == 0)
        {
            return standing;
        }

        several.Clear();
        AddNew(several, standing);
        AddNew(several, fought);
        for (int i = 0; i < captures.Count; i++)
        {
            if (string.Equals(captures[i].Place, place, StringComparison.Ordinal))
            {
                AddNew(several, [now.Dispositions.SideOf(captures[i].To)]);
            }
        }

        return several;
    }

    private static void AddNew(List<Side> sides, IReadOnlyList<Side> more)
    {
        for (int i = 0; i < more.Count; i++)
        {
            if (!sides.Contains(more[i]))
            {
                sides.Add(more[i]);
            }
        }
    }

    /// <summary>How far harm moved a faction on a day with no battle and no capture.</summary>
    /// <param name="Hostility">How often hostility between two sides had changed (<see cref="FactionDispositions.HostilityChanges"/>).</param>
    /// <param name="Standing">
    /// The sides of the armies that stood at each place it cares about (<see cref="ArmyList.SidesAt(int)"/>): other lists once
    /// an army has come or gone there, or any faction's side has changed.
    /// </param>
    private sealed record Known(Dispositions By, int Hostility, IReadOnlyList<Side>[] Standing)
    {
        /// <summary>Whether it would move it as far today, another such day. <paramref name="cares"/> are the places it cares about.</summary>
        public bool StillHolds(int[] cares, TickContext now)
        {
            if (Hostility != now.Dispositions.HostilityChanges.Count)
            {
                return false;
            }

            for (int i = 0; i < cares.Length; i++)
            {
                if (!ReferenceEquals(Standing[i], now.Armies.SidesAt(cares[i])))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
