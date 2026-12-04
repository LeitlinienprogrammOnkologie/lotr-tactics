using LotrTactics.Core.Batches;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// <see cref="FateReach"/> on a scenario whose one hinge, "turn", is an even chance on tick 2, so what it ought to measure is
/// known: a point makes that two in three, or one in three (ADR-0010). Over 1,000 runs a share strays from that by up to
/// about six percentage points, four standard errors.
/// </summary>
public class FateReachTests
{
    private static readonly Scenario TheTurn = TestScenario.Load(TestScenario.Replace(
        TestScenario.WithAnchors(
            TestScenario.Json("23 September 3018", "30 September 3018"),
            """
            {
              "id": "turn", "name": "The turn", "hinge": true, "source": "a legend of the turn", "probability": 0.5,
              "preconditions": [ { "kind": "dateWindow", "from": "25 September 3018" } ],
              "template": "{date}: The turn comes."
            }
            """),
        "\"endConditions\": [",
        """
        "fate": { "budget": 3, "odds": { "perPoint": 2, "limit": 4, "early": { "days": 30, "factor": 1.5 }, "withdrawal": { "returns": 0.5 } } },
          "endConditions": [
        """));

    [Fact]
    public void TheShiftIsHowMuchMoreOftenAnOutcomeComesAboutWithThePlacementsThanWithoutOnBothSeedRanges()
    {
        var reach = new FateReach(TheTurn, Turned);

        var raised = reach.With(new Placement("turn", +1, Tick: 0));
        var lowered = reach.With(new Placement("turn", -1, Tick: 1));

        Assert.Equal([new SeedRange(1, 1000), new SeedRange(1001, 1000)], raised.Select(s => s.Seeds));
        Assert.Equal([new SeedRange(1, 1000), new SeedRange(1001, 1000)], lowered.Select(s => s.Seeds));
        Assert.All(raised, s => AssertAbout(without: 0.5, with: 0.667, shift: +0.167, s));
        Assert.All(lowered, s => AssertAbout(without: 0.5, with: 0.333, shift: -0.167, s));
    }

    /// <summary>In a whole world the runs without placements are a large part of the cost, so they're played once for all plans.</summary>
    [Fact]
    public void TheRunsWithoutPlacementsArePlayedOnceHoweverManyPlansAreMeasured()
    {
        var ticks = new List<int>();
        var reach = new FateReach(TheTurn, run => Recorded(run, ticks));

        reach.With(new Placement("turn", +1, Tick: 0));
        reach.With(new Placement("turn", +2, Tick: 0));

        Assert.Equal(3 * 2000, ticks.Count);
        Assert.All(ticks, tick => Assert.Equal(7, tick));
    }

    /// <summary>An arc's outcome can be settled long before the war's end, and the rest of the war would be most of the cost.</summary>
    [Fact]
    public void ARunIsPlayedNoFurtherThanTheDayItsOutcomeIsSettled()
    {
        var ticks = new List<int>();
        var reach = new FateReach(TheTurn, run => Recorded(run, ticks), settled: run => run.AnchorRolls.Count > 0);

        var shifts = reach.With(new Placement("turn", +1, Tick: 0));

        Assert.All(ticks, tick => Assert.Equal(3, tick));
        Assert.Equal(new FateReach(TheTurn, Turned).With(new Placement("turn", +1, Tick: 0)), shifts);
    }

    private static bool Recorded(Run run, List<int> ticks)
    {
        ticks.Add(run.Tick);
        return Turned(run);
    }

    private static bool Turned(Run run) => run.AnchorRolls.Any(r => r.Fired);

    private static void AssertAbout(double without, double with, double shift, OutcomeShift measured)
    {
        Assert.Equal(without, measured.Without, tolerance: 0.06);
        Assert.Equal(with, measured.With, tolerance: 0.06);
        Assert.Equal(shift, measured.Shift, tolerance: 0.06);
    }
}
