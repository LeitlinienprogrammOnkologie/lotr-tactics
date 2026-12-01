using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.GoalArmy;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Armies strive to hold, capture and protect places as well as to reach them, and choose where to march by scoring each
/// way they could go against their weighted goals and what their faction believes (design §7, spec "Goals", ADR-0002).
/// The scenarios are on <see cref="Scenarios.TestScenario.TravelMap"/>: Ashford, Brookend a day and a half on by road,
/// Coldwell a day beyond Brookend.
/// </summary>
public class ArmyGoalTests
{
    [Fact]
    public void AnArmyWithAHoldGoalStaysAtItsPlaceThoughALesserGoalLiesElsewhere()
    {
        var run = Run.Start(
            Load(Json(armies: [Army("guard", "west", "brookend", 500, Goal("holdPlace", "brookend", 2), Goal("reachPlace", "coldwell"))])),
            seed: 1);

        run.SimulateTicks(5);

        Assert.Equal(new AtPlace("brookend"), Assert.Single(run.Armies).Position);
    }

    [Theory]
    [InlineData("brookend")]
    [InlineData("coldwell")]
    public void AnArmyHoldingOneOfTwoNearbyPlacesItHoldsStaysThereInsteadOfSwingingBetweenThem(string at)
    {
        // At a march pace of 0.1 the road between Brookend and Coldwell takes the guard a tenth of a day, and both goals
        // weigh the same.
        var run = Run.Start(
            Load(Json(armies: [
                Army("guard", "west", at, 500, Goal("holdPlace", "brookend"), Goal("holdPlace", "coldwell")).Replace(
                    "\"goals\"", "\"marchPace\": 0.1, \"goals\"", StringComparison.Ordinal)])),
            seed: 1);

        run.SimulateTicks(5);

        Assert.Equal(new AtPlace(at), Assert.Single(run.Armies).Position);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("march from", StringComparison.Ordinal));
    }

    [Fact]
    public void AnArmyMarchingOnTwoNearbyPlacesItHoldsSettlesAtTheFirstItReachesInsteadOfSwingingBetweenThem()
    {
        // From Ashford the guard, at a march pace of 0.1, come to Brookend in less than a day, with Coldwell a tenth of a
        // day beyond.
        var run = Run.Start(
            Load(Json(armies: [
                Army("guard", "west", "ashford", 500, Goal("holdPlace", "brookend"), Goal("holdPlace", "coldwell")).Replace(
                    "\"goals\"", "\"marchPace\": 0.1, \"goals\"", StringComparison.Ordinal)])),
            seed: 1);

        run.SimulateTicks(5);

        Assert.Equal(new AtPlace("brookend"), Assert.Single(run.Armies).Position);
        Assert.Equal(
            ["23 September 3018: The guard march from Ashford for Brookend."],
            run.Chronicle.Entries.Select(e => e.Text).Where(t => t.Contains("march from", StringComparison.Ordinal)));
    }

    [Fact]
    public void AnArmyWithACaptureGoalMarchesOnThePlaceAndAfterWinningItHoldsIt()
    {
        // The east's few at Coldwell lose more than their strength in the first round, whatever the noise.
        var scenario = Load(Json(
            armies: [Army("host", "west", "ashford", 1000, Goal("capturePlace", "coldwell")), Army("pickets", "east", "coldwell", 20)],
            places: [Place("coldwell", owner: "east")]));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(3);
        Assert.Equal("west", run.OwnerOf("coldwell"));

        run.SimulateTicks(4);
        var army = Assert.Single(run.Armies);
        Assert.Equal(new AtPlace("coldwell"), army.Position);
        Assert.Equal("west", run.OwnerOf("coldwell"));
        Assert.Contains("25 September 3018: The pickets are destroyed at Coldwell.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void AnArmyThatBelievesAMuchStrongerArmyLiesAheadFallsBackOnAFortifiedPlaceItsSideOwns()
    {
        // The west's scouts at Coldwell sight the east's great army there on the first day. The west's army, marching
        // from Ashford to take Coldwell, learns of it when it reaches Brookend on the second day, and turns back.
        var run = Run.Start(Load(Outnumbered(new Scouts("west", "coldwell"))), seed: 1);

        run.SimulateTicks(2);
        Assert.Equal(new OnRoute("ashford-brookend", From: "brookend", To: "ashford", DaysTravelled: 0.5m), Vanguard(run).Position);

        run.SimulateTicks(5);
        Assert.Equal(new AtPlace("ashford"), Vanguard(run).Position);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("battle", StringComparison.Ordinal));
    }

    [Fact]
    public void AnArmyThatHasNotSeenTheStrongerArmyAheadMarchesOn()
    {
        // The same march with no scouts: the great army at Coldwell is unseen, so the west's army marches into it.
        var run = Run.Start(Load(Outnumbered(scouts: null)), seed: 1);

        run.SimulateTicks(2);
        Assert.Equal(new OnRoute("brookend-coldwell", From: "brookend", To: "coldwell", DaysTravelled: 0.5m), Vanguard(run).Position);

        run.SimulateTick();
        Assert.Contains("25 September 3018: battle is joined at Coldwell.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void AnArmyWithNoCautionMarchesOnWhateverItsFactionBelieves()
    {
        var run = Run.Start(Load(Outnumbered(new Scouts("west", "coldwell"), battles: "{ \"armyCaution\": 0 }")), seed: 1);

        run.SimulateTicks(2);

        Assert.Equal(new OnRoute("brookend-coldwell", From: "brookend", To: "coldwell", DaysTravelled: 0.5m), Vanguard(run).Position);
    }

    [Fact]
    public void FactionsAtABattleLearnThatAnArmyRoutedOrDestroyedThereIsGone()
    {
        // The west's guard sight the levies at Brookend and its watch the raiders at Coldwell, then each fights a round
        // (casualty rate 0.5, no noise): the levies lose all 50 and are destroyed, and the raiders lose 1,000 of 1,500,
        // falling to 33 morale, below the rout threshold of 50. The west forgets both, so it does not go on fearing
        // armies that are no more.
        var run = Run.Start(
            Load(Json(
                armies: [
                    ArmyScenario.Army("guard", "west", "brookend", strength: 2000, morale: 100),
                    ArmyScenario.Army("levies", "east", "brookend", strength: 50, morale: 100),
                    ArmyScenario.Army("watch", "west", "coldwell", strength: 2000, morale: 100),
                    ArmyScenario.Army("raiders", "east", "coldwell", strength: 1500, morale: 100)],
                battles: BattleSection(casualtyRate: 0.5, noise: 0, breakThreshold: 50, routThreshold: 50))),
            seed: 1);

        run.SimulateTick();

        Assert.Contains("23 September 3018: The levies are destroyed at Brookend.", run.Chronicle.Entries.Select(e => e.Text));
        Assert.Contains("23 September 3018: The raiders break and scatter at Coldwell.", run.Chronicle.Entries.Select(e => e.Text));
        Assert.Empty(run.BeliefsOf("west").Armies);
    }

    /// <summary>
    /// The west's vanguard, 100 strong, sets out from Ashford, a fortified place the west owns, to capture Coldwell, where
    /// the east's army of 1,000 stands. With the scenario's detection reach of 0, armies see only what is at their own
    /// place or on their own route.
    /// </summary>
    private static string Outnumbered(Scouts? scouts, string? battles = null) =>
        Json(
            armies: [Army("vanguard", "west", "ashford", 100, Goal("capturePlace", "coldwell")), Army("host", "east", "coldwell", 1000)],
            places: [Place("ashford", owner: "west", fortifications: 3), Place("coldwell", owner: "east")],
            scouts: scouts,
            battles: battles);

    private static Core.Armies.Army Vanguard(Run run) => run.Armies.Single(a => a.Id == "vanguard");
}
