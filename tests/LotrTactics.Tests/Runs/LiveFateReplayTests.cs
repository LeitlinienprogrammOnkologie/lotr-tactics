using LotrTactics.Core.Placements;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// Fate acting on a run in progress (ADR-0004, amendment of December 2026): a run played with inputs made live is
/// replayed exactly by starting it with the inputs it ends up with. The runs are of both slice scenarios, with Fate
/// starting each with two placements and then trying, tick by tick, placements and withdrawals of its own on anchors
/// that have rolled or not, some of which the run cannot take.
/// </summary>
public class LiveFateReplayTests
{
    private const int Seeds = 60;

    private static readonly RandomStream FatesWhims = RandomStream.Named("tests/live-fate");

    private static readonly int[] Shifts = [+10, -10, +20, -30, +40, -50, +100];

    public static TheoryData<string> Scenarios => new() { "road-to-rivendell", "helms-deep" };

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void ARunPlayedWithInputsMadeLiveIsReplayedExactlyByStartingItWithItsInputs(string name)
    {
        var scenario = ScenarioNamed(name);
        int live = 0;
        int tooLate = 0;
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            var played = PlayLive(scenario, seed);
            var replayed = Run.Complete(scenario, seed, played.FateInputs);

            Assert.Equal(played.Chronicle.Entries, replayed.Chronicle.Entries);
            Assert.Equal(played.Fate.Placements, replayed.Fate.Placements);
            Assert.Equal(
                (played.Fate.Spent, played.Fate.Refunded, played.Fate.Locked, played.Fate.Free),
                (replayed.Fate.Spent, replayed.Fate.Refunded, replayed.Fate.Locked, replayed.Fate.Free));
            Assert.Equal(played.AnchorRolls, replayed.AnchorRolls);
            Assert.Equal((played.EndedBy, played.Tick), (replayed.EndedBy, replayed.Tick));
            live += played.FateInputs.Count(i => i.Tick > 0);
            tooLate += played.Fate.Placements.Count(p => p.State == PlacementState.TooLate && p.Placement.Tick > 0);
        }

        // The runs did put the replay to the test: many inputs were made live, some of them too late.
        Assert.InRange(live, Seeds, int.MaxValue);
        Assert.InRange(tooLate, 1, int.MaxValue);
    }

    /// <summary>
    /// Plays <paramref name="scenario"/> at <paramref name="seed"/> with two placements given at the start, one of them
    /// for a later tick, and on about one tick in four a placement or withdrawal made live, picked by a draw keyed on
    /// the seed and the tick. An input the run cannot take is rejected, and Fate goes on.
    /// </summary>
    private static Run PlayLive(Scenario scenario, ulong seed)
    {
        var anchors = scenario.Anchors.Select(a => a.Id).ToList();
        var random = new KeyedRandom(seed);
        var run = Run.Start(scenario, seed, [new Placement(anchors[0], +20, Tick: 0), new Placement(anchors[^1], -40, Tick: 6)]);
        while (!run.IsOver)
        {
            ulong tick = (ulong)run.Tick;
            for (ulong index = 0; Draw(random, tick, index, 4) == 0; index++)
            {
                string anchor = anchors[Draw(random, tick, index + 100, anchors.Count)];
                try
                {
                    _ = Draw(random, tick, index + 200, 3) == 0
                        ? (FateInput)run.Withdraw(anchor)
                        : run.Place(anchor, Shifts[Draw(random, tick, index + 300, Shifts.Length)]);
                }
                catch (FateException)
                {
                    // The run could not take it, and is unchanged.
                }
            }

            run.SimulateTick();
        }

        return run;
    }

    private static int Draw(KeyedRandom random, ulong tick, ulong index, int count) =>
        (int)(random.NextUInt64(new DrawKey(FatesWhims, Entity: 0, tick, index)) % (ulong)count);

    private static Scenario ScenarioNamed(string name) =>
        name == "helms-deep" ? HelmsDeep.Scenario : Milestone.Scenario;
}
