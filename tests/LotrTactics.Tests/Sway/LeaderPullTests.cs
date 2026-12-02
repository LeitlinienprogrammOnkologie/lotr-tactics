using LotrTactics.Core.Anchors;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Sway.SwayScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// Each day a faction's leader pulls its disposition toward the side they are in play for, by the scenario's
/// <c>sway.leaderPull</c>, stopping at ±100, and its side follows (spec "Faction leaders"). The scenarios are
/// <see cref="SwayScenario"/>s, each faction led by its one member where the test says so.
/// </summary>
public class LeaderPullTests
{
    [Fact]
    public void AnActiveGoodLeaderBringsBackAFactionSwayedTowardNeutral()
    {
        // The West is swayed to +40, still good, on the first day, and its warden pulls it back by 5 a day from then on.
        var scenario = Load(WithSway(Led(Json(west: 80), West), "\"leaderPull\": 5"), Anchor("swaying", Shift(West, -40)));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();
        Assert.Equal(45, run.DispositionOf(West));
        while (!run.IsOver)
        {
            run.SimulateTick();
        }

        Assert.Equal((80, TestSides.Good), (run.DispositionOf(West), run.SideOfFaction(West)));
        Assert.Empty(run.SideChanges);
    }

    [Fact]
    public void AnActiveLeaderOfAFactionThatStartedNeutralHoldsItOnTheSideItJoined()
    {
        // The woodfolk are roused from +40 to +70 on the first day, joining the good side, and from that evening their
        // elder pulls them further onto it by 5 a day.
        var scenario = Load(WithSway(Led(Json(woodfolk: 40), Woodfolk), "\"leaderPull\": 5"), Anchor("rousing", Shift(Woodfolk, 30)));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();
        Assert.Equal((75, TestSides.Good), (run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));
        while (!run.IsOver)
        {
            run.SimulateTick();
        }

        Assert.Equal((100, TestSides.Good), (run.DispositionOf(Woodfolk), run.SideOfFaction(Woodfolk)));
        Assert.Equal([new SideChange(0, Woodfolk, Side.Neutral, TestSides.Good)], run.SideChanges);
    }

    [Fact]
    public void ACorruptedLeaderPullsTheirFactionTowardTheSideTheySwitchedToUntilItChangesSide()
    {
        // The warden's will fails on the first day, and he pulls the West down by 20 a day from +80: to +20 on the
        // third day, inside ±30, and to -60 on the seventh.
        var scenario = Load(WithSway(Led(Json(west: 80), West), "\"leaderPull\": 20"), Anchor("fall", ChangeState("warden", "corrupted")));

        var run = Run.Complete(scenario, seed: 1);

        Assert.Equal((-80, TestSides.Evil), (run.DispositionOf(West), run.SideOfFaction(West)));
        Assert.Equal([new SideChange(2, West, TestSides.Good, Side.Neutral), new SideChange(6, West, Side.Neutral, TestSides.Evil)], run.SideChanges);
        Assert.Equal(
            ["25 September 3018: The West fall back to neutral.", "29 September 3018: The West join the evil side."],
            run.Chronicle.Entries.Where(e => e.Kind is "fallsBackToNeutral" or "joins:evil").Select(e => e.Text));
        Assert.All(run.Chronicle.Entries.Where(e => e.Kind is "fallsBackToNeutral" or "joins:evil"), e => Assert.Equal([West, East, Woodfolk], e.KnownTo));
    }

    /// <summary>
    /// Leaders who pull nowhere, each with what happens to them or their faction on the first day, and the disposition
    /// their faction keeps: a captured leader, one who has given up, a leader of a faction that started neutral and is
    /// neutral still, even once it has been swayed, a faction with no leader, and a fixed faction, even under a corrupted
    /// leader. An active leader of the West would take it to +100.
    /// </summary>
    public static TheoryData<string, string, bool, bool, string?, int> PullingNowhere => new()
    {
        { "a captured leader", West, true, false, Capture("warden"), 80 },
        { "a leader who gave up", West, true, false, ChangeState("warden", "gaveUp"), 80 },
        { "a neutral leader", Woodfolk, true, false, null, 40 },
        { "a leader of a faction that started neutral and was swayed but is neutral still", Woodfolk, true, false, Shift(Woodfolk, 15), 55 },
        { "no leader", West, false, false, null, 80 },
        { "a fixed faction", West, true, true, ChangeState("warden", "corrupted"), 80 },
    };

    [Theory]
    [MemberData(nameof(PullingNowhere))]
    public void CapturedGivenUpAndNeutralLeadersAFactionWithNoLeaderAndAFixedFactionDoNotMove(
        string because, string faction, bool led, bool isFixed, string? effect, int disposition)
    {
        string json = WithSway(Json(west: 80, woodfolk: 40, fixedFactions: isFixed ? [faction] : null), "\"leaderPull\": 20");
        json = WithNoEscape(led ? Led(json, faction) : json);
        var scenario = effect is null ? Load(json) : Load(json, Anchor("blow", effect));

        var run = Run.Complete(scenario, seed: 1);

        Assert.True(run.DispositionOf(faction) == disposition, $"With {because}, {faction} should stay at {disposition}, not {run.DispositionOf(faction)}.");
        Assert.Empty(run.SideChanges);
    }

    [Fact]
    public void WithALeadersPullOfZeroNoLeaderMovesTheirFaction()
    {
        var scenario = Load(WithSway(Led(Json(west: 80), West, East), "\"leaderPull\": 0"), Anchor("fall", ChangeState("warden", "corrupted")));

        var run = Run.Complete(scenario, seed: 1);

        Assert.Equal((80, -80), (run.DispositionOf(West), run.DispositionOf(East)));
    }

    [Fact]
    public void ThePullStopsAtAHundred()
    {
        var run = Run.Start(Load(WithSway(Led(Json(west: 80, east: -80), West, East), "\"leaderPull\": 15")), seed: 1);

        run.SimulateTick();
        Assert.Equal((95, -95), (run.DispositionOf(West), run.DispositionOf(East)));
        run.SimulateTicks(2);

        Assert.Equal((100, -100), (run.DispositionOf(West), run.DispositionOf(East)));
    }

    [Fact]
    public void ALeaderWhoTakesOverPullsOnTheDayTheyDo()
    {
        // The corrupted king pulls the realm down from +100 by 10 a day until he is killed on the third day. The heir
        // takes over at the end of that day, and pulls it back up the same evening.
        var scenario = Factions.SuccessionScenario.Load(
            WithSway(Factions.SuccessionScenario.Json(), "\"leaderPull\": 10"),
            TestScenario.On("23 September 3018", "fall", ChangeState("king", "corrupted")),
            TestScenario.On("25 September 3018", "regicide", Factions.SuccessionScenario.Kill("king")));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTicks(2);
        Assert.Equal(80, run.DispositionOf(Factions.SuccessionScenario.Realm));
        run.SimulateTick();

        Assert.Equal("heir", run.LeaderOf(Factions.SuccessionScenario.Realm));
        Assert.Equal(90, run.DispositionOf(Factions.SuccessionScenario.Realm));
    }

    [Fact]
    public void AChangeOfSideThePullBringsIsSeenByAnchorsFromTheNextDay()
    {
        // The corrupted warden pulls the West inside ±30 at the end of 25 September, after that day's anchors rolled.
        var scenario = Load(
            WithSway(Led(Json(west: 80), West), "\"leaderPull\": 20"),
            Anchor("fall", ChangeState("warden", "corrupted")),
            Anchor("wavering", "", preconditions: OnSide(West, "neutral")));

        var run = Run.Complete(scenario, seed: 1);

        Assert.Equal(new SideChange(2, West, TestSides.Good, Side.Neutral), run.SideChanges[0]);
        Assert.Equal(new AnchorRoll("wavering", 3, 1, Fired: true), run.AnchorRolls.Single(r => r.Anchor == "wavering"));
    }

    /// <summary>
    /// <paramref name="json"/> in which the warden, once taken, never gets away from the raider: stealth 1 against
    /// perception 10, on a contest curve so steep that it leaves him no chance.
    /// </summary>
    private static string WithNoEscape(string json) =>
        json.Replace("\"start\": \"23 September 3018\",", "\"start\": \"23 September 3018\",\n  \"contests\": { \"steepness\": 5 },", StringComparison.Ordinal)
            .Replace("{ \"id\": \"warden\", \"name\": \"The warden\" }", "{ \"id\": \"warden\", \"name\": \"The warden\", \"ratings\": { \"stealth\": 1 } }", StringComparison.Ordinal)
            .Replace("{ \"id\": \"raider\", \"name\": \"The raider\" }", "{ \"id\": \"raider\", \"name\": \"The raider\", \"ratings\": { \"perception\": 10 } }", StringComparison.Ordinal);
}
