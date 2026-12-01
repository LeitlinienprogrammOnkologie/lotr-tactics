using LotrTactics.Core.Characters;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Items;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// An incident's adjustPool moves the hope or will of a company's members who act, all of them or one drawn at random,
/// and never takes a pool below 1 (design §4.1, ADR-0007). The scenarios are <see cref="IncidentScenario"/>s: the walkers
/// (the walker and the friend) wait at Ashford.
/// </summary>
public class IncidentPoolTests
{
    [Fact]
    public void AnIncidentForOneMemberMovesTheDrawnMembersPoolAndNamesThem()
    {
        var run = MeetAtAshford(
            HalfHope,
            IncidentScenario.Incident(
                "letter",
                $"{IncidentScenario.AdjustPool("hope", 15, who: "one")}, {IncidentScenario.AdjustPool("will", -5, who: "one")}",
                template: "{date}: {character} of {subject} gets a letter at {place}."));

        string drawn = run.PoolsOf("walker").Hope == 65 ? "walker" : "friend";
        string other = drawn == "walker" ? "friend" : "walker";
        Assert.Equal(new Pools(Will: 95, Hope: 65), run.PoolsOf(drawn));
        Assert.Equal(new Pools(Will: 100, Hope: 50), run.PoolsOf(other));
        Assert.Equal(
            $"23 September 3018: The {drawn} of The walkers gets a letter at Ashford.",
            Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)).Text);
    }

    [Fact]
    public void OneMemberIsDrawnBySeedSoBothMembersAreDrawnOnSomeSeeds()
    {
        var scenario = IncidentScenario.Load(
            HalfHope,
            IncidentScenario.File(("ashford", IncidentScenario.Incident("letter", IncidentScenario.AdjustPool("hope", 10, who: "one")))));

        var drawn = Enumerable.Range(1, 20).Select(seed => Met(scenario, (ulong)seed).PoolsOf("walker").Hope == 60 ? "walker" : "friend").ToList();

        Assert.Contains("walker", drawn);
        Assert.Contains("friend", drawn);
        Assert.Equal(drawn, Enumerable.Range(1, 20).Select(seed => Met(scenario, (ulong)seed).PoolsOf("walker").Hope == 60 ? "walker" : "friend"));
    }

    [Fact]
    public void AnIncidentNeverTakesAPoolBelow1NorLowersOneAlreadyBelowIt()
    {
        var run = MeetAtAshford(
            WillScenario.WithPools(WillScenario.WithPools(IncidentScenario.Json(), "walker", "\"will\": 30, \"hope\": 5"), "friend", "\"will\": 0.5, \"hope\": 0.5"),
            IncidentScenario.Incident("storm", $"{IncidentScenario.AdjustPool("hope", -40)}, {IncidentScenario.AdjustPool("will", -40)}"));

        Assert.Equal(new Pools(Will: 1, Hope: 1), run.PoolsOf("walker"));
        Assert.Equal(new Pools(Will: 0.5, Hope: 0.5), run.PoolsOf("friend"));
    }

    [Fact]
    public void AnIncidentRaisesAPoolNoHigherThan100()
    {
        var run = MeetAtAshford(
            WillScenario.WithPools(IncidentScenario.Json(), "walker", "\"hope\": 95"),
            IncidentScenario.Incident("feast", IncidentScenario.AdjustPool("hope", 20)));

        Assert.Equal(100, run.PoolsOf("walker").Hope);
        Assert.Equal(100, run.PoolsOf("friend").Hope);
    }

    /// <summary>The scenario with the walker's and the friend's hope at 50.</summary>
    private static string HalfHope =>
        WillScenario.WithPools(WillScenario.WithPools(IncidentScenario.Json(), "walker", "\"hope\": 50"), "friend", "\"hope\": 50");

    private static Run MeetAtAshford(string json, string incident)
    {
        var run = Run.Start(IncidentScenario.Load(json, IncidentScenario.File(("ashford", incident))), seed: 1);
        run.SimulateTick();
        return run;
    }

    private static Run Met(Core.Scenarios.Scenario scenario, ulong seed)
    {
        var run = Run.Start(scenario, seed);
        run.SimulateTick();
        return run;
    }
}
