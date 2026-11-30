using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// The lure effect (design §5): each character who acts, other than the holder, whose company stands within the lure's
/// range of the holder's, gets a goal to acquire the item (design §7). Its weight is the pull of the item's power against
/// their will: the lure's strength times the share of a full will they lack. The scenarios are
/// <see cref="EncounterScenario"/>s with the walker holding the trinket, and the friend travelling with the walker.
/// </summary>
public class LureGoalTests
{
    [Fact]
    public void ACompanionFeelsAPullOfTheItemsStrengthAgainstTheirWill()
    {
        // The friend lacks three quarters of a full will, so a lure of 4 pulls on them with a weight of 3.
        var scenario = Load(LureScenario.Lure(strength: 4), ridersAt: "coldwell", friendsWill: 25, ridersWill: 0.5);

        var run = Run.Start(scenario, seed: 1);

        Assert.Equal([new AcquireItemGoal("trinket", Weight: 3)], run.LureGoalsOf("friend"));
        Assert.Empty(run.LureGoalsOf("walker"));
        Assert.Empty(run.LureGoalsOf("rider"));
    }

    [Fact]
    public void ACharacterWithAFullWillFeelsNoPull()
    {
        var scenario = Load(LureScenario.Lure(strength: 4), ridersAt: "coldwell", friendsWill: 100);

        Assert.Empty(Run.Start(scenario, seed: 1).LureGoalsOf("friend"));
    }

    [Theory]
    [InlineData("ashford", 0, true)]
    [InlineData("brookend", 1.5, true)]     // a day and a half from Ashford
    [InlineData("brookend", 1, false)]
    [InlineData("coldwell", 2.5, true)]     // by way of Brookend
    [InlineData("dunmere", 3, true)]
    [InlineData("dunmere", 2.9, false)]
    public void ThePullReachesThoseWithinTheLuresRangeInTravelDays(string ridersAt, double range, bool feelsIt)
    {
        var scenario = Load(LureScenario.Lure(strength: 4, range), ridersAt, ridersWill: 50);

        var goals = Run.Start(scenario, seed: 1).LureGoalsOf("rider");

        Assert.Equal(feelsIt ? [new AcquireItemGoal("trinket", Weight: 2)] : [], goals);
    }

    [Theory]
    [InlineData("brookend", 0.5, true)]     // the rest of the way to Brookend
    [InlineData("brookend", 0.4, false)]
    [InlineData("coldwell", 1.5, true)]
    [InlineData("ashford", 1, true)]        // back the way the walker came
    [InlineData("dunmere", 3.5, true)]      // by way of Brookend and Coldwell, not back through Ashford
    [InlineData("dunmere", 3.4, false)]
    public void TheRangeCountsFromWhereTheHolderIsPartWayAlongARoute(string ridersAt, double range, bool feelsIt)
    {
        // After a day the walker is one day along the day and a half to Brookend.
        var scenario = Load(LureScenario.Lure(strength: 4, range), ridersAt, ridersWill: 50, walkerGoes: "brookend");
        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();
        Assert.Equal(new OnRoute("ashford-brookend", "ashford", "brookend", 1), run.Companies.Single(c => c.Id == "walkers").Position);

        Assert.Equal(feelsIt ? [new AcquireItemGoal("trinket", Weight: 2)] : [], run.LureGoalsOf("rider"));
    }

    /// <summary>
    /// Both factions are on the good side, so that no one falls upon anyone. The rider waits at <paramref name="ridersAt"/>,
    /// and only the walker has a goal place.
    /// </summary>
    private static Scenario Load(
        string lure, string ridersAt, double friendsWill = 100, double ridersWill = 100, string? walkerGoes = null)
    {
        string json = LureScenario.WithItems(
            EncounterScenario.Json(friend: new Stats(), ridersAt: ridersAt, walkerGoes: walkerGoes, huntersDisposition: 100),
            WillScenario.Item("trinket", holder: "walker", lure));
        json = WillScenario.WithPools(json, "friend", FormattableString.Invariant($"\"will\": {friendsWill}"));
        return EncounterScenario.Load(WillScenario.WithPools(json, "rider", FormattableString.Invariant($"\"will\": {ridersWill}")));
    }
}
