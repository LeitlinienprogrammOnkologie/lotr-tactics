using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// An army can have a leader, a character who marches with it (spec "World model additions"; design §5). The leader's
/// company goes where the army goes and makes no way of its own while they lead it. When the leader is killed, subdued
/// or gives up, the army loses the scenario's leaderless morale and goes on without a leader, and the chronicle notes it.
/// </summary>
public class ArmyLeaderTests
{
    [Fact]
    public void TheLeadersCompanyMarchesWithTheArmyInsteadOfGoingItsOwnWay()
    {
        // The king would make for Dunmere, but leads the riders, who march for Coldwell: a day and a half to Brookend and
        // a day on. The bard travels with the king.
        var run = Run.Start(
            Load(JsonWithPeople(
                armies: [Led(Army("riders", "west", "ashford", goes: "coldwell"), "king")],
                people: [new Person("king", "west", "ashford", Company: "court", Goes: "dunmere"), new Person("bard", "west", "ashford", Company: "court")])),
            seed: 1);

        run.SimulateTick();
        Assert.Equal("king", Assert.Single(run.Armies).Leader);
        var court = Assert.Single(run.Companies);
        Assert.Equal(["king", "bard"], court.Members);
        Assert.Equal(new OnRoute("ashford-brookend", "ashford", "brookend", 1), court.Position);

        run.SimulateTicks(2);
        Assert.Equal(new AtPlace("coldwell"), Assert.Single(run.Armies).Position);
        Assert.Equal(new AtPlace("coldwell"), Assert.Single(run.Companies).Position);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("The court", StringComparison.Ordinal));
    }

    [Fact]
    public void TheLeadersCompanyRetreatsWithTheArmyOnTheDayItBreaks()
    {
        // The riders, at 50 morale, lose about 300 of their 1000 to the far stronger raiders at Brookend, and so about 30
        // morale, breaking below the default threshold of 30 without routing: they retreat along a route to a place
        // without enemies, and the king with them.
        var run = Run.Start(
            Load(JsonWithPeople(
                [Led(Army("riders", "west", "brookend", strength: 1000, morale: 50), "king"), Army("raiders", "east", "brookend", strength: 3000, morale: 100)],
                [new Person("king", "west", "brookend", Leadership: 1)])),
            seed: 1);

        run.SimulateTick();

        var riders = run.Armies.Single(a => a.Id == "riders");
        Assert.IsType<OnRoute>(riders.Position);
        Assert.Equal(riders.Position, Assert.Single(run.Companies).Position);
    }

    [Theory]
    [InlineData("""{ "kind": "changeState", "character": "king", "state": "killed", "byCompanyOf": "warlord" }""", "")]
    [InlineData("""{ "kind": "changeState", "character": "king", "state": "subdued", "byCompanyOf": "warlord" }""", "")]
    [InlineData("""{ "kind": "changeState", "character": "king", "state": "gaveUp" }""", "")]
    [InlineData("""{ "kind": "changeState", "character": "king", "state": "corrupted", "side": "evil" }""", ", east")]
    public void AnArmyWhoseLeaderAnAnchorTakesLosesTheLeaderlessMoraleAndGoesOnWithoutALeader(string effect, string alsoKnownTo)
    {
        // The anchor fires at the end of the first day. A corrupted king reports to the east, whose side they are on now.
        var run = Run.Start(
            Load(
                JsonWithPeople(
                    [Led(Army("riders", "west", "ashford", morale: 70), "king")],
                    [new Person("king", "west", "ashford", Company: "court"), new Person("bard", "west", "ashford", Company: "court"), new Person("warlord", "east", "dunmere")],
                    battles: """{ "leaderlessMoraleLoss": 25 }"""),
                Runs.EffectScenario.Anchor("blow", effect)),
            seed: 1);

        run.SimulateTick();

        var riders = Assert.Single(run.Armies);
        Assert.Equal((null, 45.0), (riders.Leader, riders.Morale));
        Assert.Equal(
            [
                $"23 September 3018: The riders lose The king and fight on without a leader. [west{alsoKnownTo}]",
                "23 September 3018: The riders take Ashford for The West. [west]",
            ],
            run.Chronicle.Entries.TakeLast(2).Select(Known));

        // The army stays leaderless, losing no more morale on later days.
        run.SimulateTick();
        Assert.Equal((null, 45.0), (Assert.Single(run.Armies).Leader, Assert.Single(run.Armies).Morale));
    }

    [Fact]
    public void OnceTheLeaderIsGoneTheirCompanyGoesItsOwnWayAgain()
    {
        // The riders hold Ashford. When the king gives up, the bard, travelling with them, makes for Brookend.
        var run = Run.Start(
            Load(
                JsonWithPeople(
                    [Led(Army("riders", "west", "ashford"), "king")],
                    [new Person("king", "west", "ashford", Company: "court"), new Person("bard", "west", "ashford", Company: "court", Goes: "brookend")]),
                Runs.EffectScenario.Anchor("despair", """{ "kind": "changeState", "character": "king", "state": "gaveUp" }""")),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(new AtPlace("ashford"), Assert.Single(run.Companies).Position);

        run.SimulateTick();
        Assert.Equal(new OnRoute("ashford-brookend", "ashford", "brookend", 1), Assert.Single(run.Companies).Position);
        Assert.Equal(new AtPlace("ashford"), Assert.Single(run.Armies).Position);
    }

    [Fact]
    public void ALeaderTakenInAnEncounterLeavesTheArmyLeaderlessToo()
    {
        // The warlord waits at Ashford hunting the king and is far the stronger: on most seeds he spots the king's company
        // (perception 10 against stealth 5) and falls upon it on the first day, taking or killing the king (prowess 10
        // against 1). The morale lost is the default 20. Standing beside the riders with no army of his own, the warlord is
        // overrun unless he slips away, which his stealth of 10 does nearly always (0.92); otherwise he makes a risk
        // contest instead of falling upon anyone.
        var scenario = Load(JsonWithPeople(
            [Led(Army("riders", "west", "ashford"), "king")],
            [new Person("king", "west", "ashford", Prowess: 1), new Person("warlord", "east", "ashford", Prowess: 10, Goes: "ashford", Hunts: "king", Stealth: 10)]));

        int taken = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            var riders = Assert.Single(run.Armies);
            if (run.StateOf("king") == Core.Characters.CharacterState.Active)
            {
                Assert.Equal(("king", 80.0), (riders.Leader, riders.Morale));
                continue;
            }

            taken++;
            Assert.Equal((null, 60.0), (riders.Leader, riders.Morale));
            Assert.Contains(run.Chronicle.Entries, e => e.Text == "23 September 3018: The riders lose The king and fight on without a leader.");
        }

        Assert.InRange(taken, 15, 20);
    }

    [Fact]
    public void AnArmyAnAnchorAddsBringsItsLeadersCompanyToItsPlace()
    {
        // The marshal and the steward wait at Dunmere; the anchor raises the guard at Brookend, under the marshal.
        var run = Run.Start(
            Load(
                WithArmyAppears(JsonWithPeople(
                    [Army("raiders", "east", "coldwell")],
                    [new Person("marshal", "west", "dunmere", Company: "household"), new Person("steward", "west", "dunmere", Company: "household")])),
                Runs.EffectScenario.Anchor("muster", $$"""{ "kind": "addArmy", "army": {{Led(Army("guard", "west", "brookend"), "marshal")}} }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal("marshal", run.Armies.Single(a => a.Id == "guard").Leader);
        Assert.Equal(new AtPlace("brookend"), Assert.Single(run.Companies).Position);
    }

    [Fact]
    public void ACompanyWithTheLeadersOfTwoArmiesMarchesWithTheOneThatJoinedLastAndTheOtherGoesOnWithoutALeader()
    {
        // The marshal leads the riders at Ashford. The anchor sends the steward to the marshal's company and raises the
        // guard at Brookend under the steward, so the company holds both leaders.
        var run = Run.Start(
            Load(
                WithArmyAppears(JsonWithPeople(
                    [Led(Army("riders", "west", "ashford", morale: 70), "marshal")],
                    [new Person("marshal", "west", "ashford", Company: "household"), new Person("steward", "west", "dunmere")],
                    battles: """{ "leaderlessMoraleLoss": 25 }""")),
                Runs.EffectScenario.Anchor(
                    "muster",
                    $$"""
                    { "kind": "joinCompany", "character": "steward", "companyOf": "marshal" },
                    { "kind": "addArmy", "army": {{Led(Army("guard", "west", "brookend"), "steward")}} }
                    """)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal([("riders", null, 45.0), ("guard", "steward", 80.0)], run.Armies.Select(a => (a.Id, a.Leader, a.Morale)));
        Assert.Contains("23 September 3018: The riders lose The marshal and fight on without a leader.", run.Chronicle.Entries.Select(e => e.Text));

        run.SimulateTicks(2);
        var household = Assert.Single(run.Companies);
        Assert.Equal(["marshal", "steward"], household.Members);
        Assert.Equal(new AtPlace("brookend"), household.Position);
        Assert.Equal(new AtPlace("ashford"), run.Armies.Single(a => a.Id == "riders").Position);
    }

    [Fact]
    public void AnArmyAnAnchorAddsWhenItsLeaderCanNoLongerLeadComesWithoutALeaderAndLosesNoMorale()
    {
        var run = Run.Start(
            Load(
                WithArmyAppears(JsonWithPeople([], [new Person("marshal", "west", "dunmere"), new Person("warlord", "east", "coldwell")])),
                Runs.EffectScenario.Anchor(
                    "muster",
                    $$"""
                    { "kind": "changeState", "character": "marshal", "state": "killed", "byCompanyOf": "warlord" },
                    { "kind": "addArmy", "army": {{Led(Army("guard", "west", "brookend", morale: 80), "marshal")}} }
                    """)),
            seed: 1);

        run.SimulateTick();

        var guard = Assert.Single(run.Armies);
        Assert.Equal((null, 80.0), (guard.Leader, guard.Morale));
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("without a leader", StringComparison.Ordinal));
    }

    private static string Known(Core.Chronicles.ChronicleEntry entry) => $"{entry.Text} [{string.Join(", ", entry.KnownTo)}]";
}
