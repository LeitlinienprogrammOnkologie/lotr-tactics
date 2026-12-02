using LotrTactics.Core.Factions;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Sway.SwayScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// With two sides hostile to each other, a disposition toward each side is exactly the single disposition the engine had
/// before (spec "Dispositions toward each side", "Testing Decisions"): toward the first side d, toward the second -d, and
/// the side the old rules gave, a faction joining the good side at +60, the evil side at -60, and falling back to neutral
/// inside ±30. Many random sequences of moves, toward and away from either side, are played through a run's anchors and
/// checked against those old rules, written out here on one number. The scenarios are <see cref="SwayScenario"/>s.
/// </summary>
public class TwoSideEquivalenceTests
{
    private const int Scenarios = 60;

    private const int MovesEach = 8;

    private static readonly RandomStream Stream = RandomStream.Named("two-side-equivalence-test");

    private static readonly string[] Factions = [West, East, Woodfolk];

    [Fact]
    public void RandomSequencesOfMovesGiveTheDispositionsAndSidesOfTheSingleNumberRules()
    {
        var random = new KeyedRandom(seed: 7);
        for (ulong n = 0; n < Scenarios; n++)
        {
            var starts = Factions.Select((_, f) => Between(random, Key(n, f, 0), -100, 100)).ToArray();
            var moves = Factions.Select((_, f) => Enumerable.Range(1, MovesEach).Select(m => MoveOf(random, n, f, m)).ToArray()).ToArray();
            var anchors = Factions.Select((faction, f) => Anchor($"moves-{faction}", string.Join(", ", moves[f].Select(m => m.Json(faction))))).ToArray();

            var run = Run.Start(Load(Json(west: starts[0], east: starts[1], woodfolk: starts[2]), anchors), seed: 1);
            run.SimulateTick();

            for (int f = 0; f < Factions.Length; f++)
            {
                var (disposition, side, changes) = OldRules(starts[f], moves[f].Select(m => m.TowardGood));
                string faction = Factions[f];
                string sequence = $"{faction} from {starts[f]} by {string.Join(", ", moves[f].Select(m => m.TowardGood))}";
                Assert.True(
                    (run.DispositionOf(faction, TestSides.Good), run.DispositionOf(faction, TestSides.Evil), run.SideOfFaction(faction)) == (disposition, -disposition, side),
                    $"{sequence}: expected {disposition}, {side.Id}, but the run has {run.DispositionsOf(faction)}, {run.SideOfFaction(faction).Id}.");
                Assert.Equal(changes, run.SideChanges.Where(c => c.Faction == faction).Select(c => (c.From, c.To)));
            }
        }
    }

    /// <summary>
    /// The old rules on one number, the disposition toward the good side: each move added and clamped to ±100, and the
    /// side following, joining at ±60 and falling back to neutral inside ±30.
    /// </summary>
    private static (int Disposition, Side Side, List<(Side From, Side To)> Changes) OldRules(int start, IEnumerable<int> moves)
    {
        int disposition = start;
        var side = Reached(disposition) ?? Side.Neutral;
        var changes = new List<(Side, Side)>();
        foreach (int by in moves)
        {
            disposition = Math.Clamp(disposition + by, -100, 100);
            var after = Reached(disposition)
                ?? (side == TestSides.Good && disposition >= 30 ? TestSides.Good
                : side == TestSides.Evil && disposition <= -30 ? TestSides.Evil
                : Side.Neutral);
            if (after != side)
            {
                changes.Add((side, after));
                side = after;
            }
        }

        return (disposition, side, changes);

        static Side? Reached(int d) => d >= 60 ? TestSides.Good : d <= -60 ? TestSides.Evil : null;
    }

    /// <summary>A random move: toward or away from the good or the evil side, by 1 to 120.</summary>
    private static Move MoveOf(KeyedRandom random, ulong n, int faction, int m) =>
        new(Between(random, Key(n, faction, m), 0, 1) == 0 ? "good" : "evil", Between(random, Key(n, faction, m, 1), 0, 1) == 0, Between(random, Key(n, faction, m, 2), 1, 120));

    private static int Between(KeyedRandom random, DrawKey key, int lowest, int highest) =>
        lowest + (int)(random.NextUInt64(key) % (ulong)(highest - lowest + 1));

    private static DrawKey Key(ulong scenario, int faction, int move, ulong index = 0) =>
        new(Stream, Entity: scenario, Tick: (ulong)((faction * 100) + move), Index: index);

    /// <param name="Side">The id of the side the move is toward or away from.</param>
    /// <param name="Toward">Whether it is toward the side, or away from it.</param>
    private sealed record Move(string Side, bool Toward, int By)
    {
        /// <summary>How far the move takes the disposition toward the good side, the one number the old rules kept.</summary>
        public int TowardGood => (Side == "good") == Toward ? By : -By;

        public string Json(string faction) =>
            $$"""{ "kind": "shiftDisposition", "faction": "{{faction}}", "{{(Toward ? "toward" : "awayFrom")}}": "{{Side}}", "by": {{By}} }""";
    }
}
