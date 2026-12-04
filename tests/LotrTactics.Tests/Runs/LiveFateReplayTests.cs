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
/// that have rolled or not, some of which the run cannot take. They are played with the slices' own price, and with the
/// odds price (ADR-0010) and every anchor a hinge, where Fate is refused more.
/// </summary>
public class LiveFateReplayTests
{
    private const int Seeds = 60;

    private static readonly RandomStream FatesWhims = RandomStream.Named("tests/live-fate");

    private static readonly int[] PercentagePoints = [+10, -10, +20, -30, +40, -50, +100];

    private static readonly int[] WholePoints = [+1, -1, +3, -2, +2, -3, +4];

    public static TheoryData<string> Scenarios => new() { "road-to-rivendell", "helms-deep" };

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void ARunPlayedWithInputsMadeLiveIsReplayedExactlyByStartingItWithItsInputs(string name)
    {
        var scenario = ScenarioNamed(name);

        PlayAndReplay(scenario, PercentagePoints, [new Placement(scenario.Anchors[0].Id, +20, Tick: 0), new Placement(scenario.Anchors[^1].Id, -40, Tick: 6)]);
    }

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void SoIsOneWhereFatePlacesPointsOnHinges(string name)
    {
        var scenario = ScenarioNamed(name);
        scenario = scenario with
        {
            Fate = new FateRules(Budget: 12, new OddsPrice(PerPoint: 2, Limit: 4, EarlyDays: 3, EarlyFactor: 1.5, WithdrawalReturns: 0.5m)),
            Anchors = [.. scenario.Anchors.Select(a => a with { Hinge = true })],
        };

        var refusals = PlayAndReplay(scenario, WholePoints, [new Placement(scenario.Anchors[0].Id, +1, Tick: 0), new Placement(scenario.Anchors[^1].Id, -2, Tick: 6)]);

        // The price's own rules turned some away, for what stands now and for what is given for a later tick.
        Assert.Contains(refusals, r => r.Contains("at most 4 can stand on one hinge", StringComparison.Ordinal));
        Assert.Contains(refusals, r => r.Contains("never stand on one hinge together", StringComparison.Ordinal));
        Assert.Contains(refusals, r => r.Contains("could not be replayed", StringComparison.Ordinal) && r.Contains("on one hinge", StringComparison.Ordinal));
    }

    /// <summary>Plays <paramref name="scenario"/> live at each seed and checks that its inputs replay it.</summary>
    /// <returns>Why each input the runs could not take was refused.</returns>
    private static List<string> PlayAndReplay(Scenario scenario, int[] shifts, Placement[] given)
    {
        var refusals = new List<string>();
        int live = 0;
        int tooLate = 0;
        decimal lost = 0;
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            var played = PlayLive(scenario, seed, shifts, given, refusals);
            var replayed = Run.Complete(scenario, seed, played.FateInputs);

            Assert.Equal(played.Chronicle.Entries, replayed.Chronicle.Entries);
            Assert.Equal(played.Fate.Placements, replayed.Fate.Placements);
            Assert.Equal(
                (played.Fate.Spent, played.Fate.Refunded, played.Fate.Lost, played.Fate.Locked, played.Fate.Free),
                (replayed.Fate.Spent, replayed.Fate.Refunded, replayed.Fate.Lost, replayed.Fate.Locked, replayed.Fate.Free));
            Assert.Equal(played.AnchorRolls, replayed.AnchorRolls);
            Assert.Equal((played.EndedBy, played.Tick), (replayed.EndedBy, replayed.Tick));
            live += played.FateInputs.Count(i => i.Tick > 0);
            tooLate += played.Fate.Placements.Count(p => p.State == PlacementState.TooLate && p.Placement.Tick > 0);
            lost += played.Fate.Lost;
        }

        // The runs did put the replay to the test: many inputs were made live, some of them too late, and with the odds price
        // some withdrawals lost points.
        Assert.InRange(live, Seeds, int.MaxValue);
        Assert.InRange(tooLate, 1, int.MaxValue);
        Assert.True(scenario.Fate.Price is OddsPrice ? lost > 0 : lost == 0, $"{lost} points were lost.");
        return refusals;
    }

    /// <summary>
    /// Plays <paramref name="scenario"/> at <paramref name="seed"/> with the two placements <paramref name="given"/> at the
    /// start, one of them for a later tick, and on about one tick in four a placement or withdrawal made live, picked by a
    /// draw keyed on the seed and the tick. A withdrawal is from an anchor with a placement standing on it, if there is one.
    /// An input the run cannot take is rejected, and Fate goes on.
    /// </summary>
    private static Run PlayLive(Scenario scenario, ulong seed, int[] shifts, Placement[] given, List<string> refusals)
    {
        var anchors = scenario.Anchors.Select(a => a.Id).ToList();
        var random = new KeyedRandom(seed);
        var run = Run.Start(scenario, seed, given);
        while (!run.IsOver)
        {
            ulong tick = (ulong)run.Tick;
            for (ulong index = 0; Draw(random, tick, index, 4) == 0; index++)
            {
                bool withdraws = Draw(random, tick, index + 200, 3) == 0;
                var standing = run.Fate.Placements.Where(p => p.State == PlacementState.Standing).Select(p => p.Placement.Anchor).ToList();
                var among = withdraws && standing.Count > 0 ? standing : anchors;
                string anchor = among[Draw(random, tick, index + 100, among.Count)];
                try
                {
                    _ = withdraws
                        ? (FateInput)run.Withdraw(anchor)
                        : run.Place(anchor, shifts[Draw(random, tick, index + 300, shifts.Length)]);
                }
                catch (FateException e)
                {
                    // The run could not take it, and is unchanged.
                    refusals.Add(e.Message);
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
