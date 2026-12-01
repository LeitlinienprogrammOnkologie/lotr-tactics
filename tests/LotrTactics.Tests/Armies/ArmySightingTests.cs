using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Factions see armies through detection, at the scenario's reach (spec, "Beliefs about armies"; design §9, ADR-0002):
/// a company or an army searches the hostile armies in sight, with the scenario's army detection bonus, so an army within
/// reach is in practice always seen, and an army searches the hostile companies in sight through the usual contest
/// against their weakest stealth. The sighting faction remembers each army's last-known place, its strength as seen and
/// when it saw it. The scenarios are on <see cref="Scenarios.TestScenario.TravelMap"/>.
/// </summary>
public class ArmySightingTests
{
    [Fact]
    public void AnArmySightsAHostileArmyWithinReachAndItsFactionRemembersWhereItWasHowStrongAndWhen()
    {
        // After a day's march the raiders are half a travel day out of Brookend, within the guard's reach of 1. An army
        // searches with perception 5 against an army's stealth of 5 and the default bonus of 20: 0.99995.
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(
                Load(Json(armies: [Army("guard", "west", "brookend"), Army("raiders", "east", "ashford", strength: 2000, goes: "brookend")], reach: 1)),
                seed);

            run.SimulateTick();

            var belief = run.BeliefsOf("west").WhereIsArmy("raiders");
            Assert.NotNull(belief);
            Assert.Equal("east", belief.Faction);
            Assert.Equal(new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 1), belief.Position);
            Assert.Equal(2000, belief.Strength);
            Assert.Equal(0, belief.Tick);
            Assert.Equal(1, belief.AgeOn(run.Tick));
            Assert.Equal("brookend", belief.Place);
            Assert.Equal(new AtPlace("brookend"), run.BeliefsOf("east").WhereIsArmy("guard")?.Position);
        }
    }

    [Fact]
    public void OnlyEnemiesSightArmies()
    {
        // Within reach of the guard of the West are hillfolk, who are neutral, and more troops of the West.
        var run = Run.Start(
            Load(Json(
                armies: [Army("guard", "west", "brookend"), Army("herders", "hillfolk", "ashford", goes: "brookend"), Army("levies", "west", "ashford", goes: "brookend")],
                reach: 1)),
            seed: 1);

        run.SimulateTick();

        Assert.Empty(run.BeliefsOf("west").Armies);
        Assert.Empty(run.BeliefsOf("hillfolk").Armies);
        Assert.Equal(
            ["23 September 3018: the run starts."],
            run.Chronicle.Entries.Select(e => e.Text).Where(t => !t.Contains("march", StringComparison.Ordinal) && !t.Contains(" take ", StringComparison.Ordinal)));
    }

    [Fact]
    public void ACompanyWithinReachOfAHostileArmyNearlyAlwaysSightsIt()
    {
        // The scouts are poor at searching (perception 1), but an army's stealth of 5 and the bonus of 20 leave them
        // 0.99966.
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(
                Load(Json(
                    armies: [Army("raiders", "east", "ashford", strength: 2000, goes: "brookend")],
                    scouts: new Scouts("west", "brookend", Perception: 1, Stealth: 10),
                    reach: 1)),
                seed);

            run.SimulateTick();

            var belief = run.BeliefsOf("west").WhereIsArmy("raiders");
            Assert.NotNull(belief);
            Assert.Equal((2000, 0), (belief.Strength, belief.Tick));
            Assert.Equal(new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 1), belief.Position);
        }
    }

    [Fact]
    public void AnArmySightsAHostileCompanyThroughTheContestAgainstItsWeakestStealth()
    {
        // An army searches with perception 5 and no bonus: against stealth 1 it succeeds with 0.88, against stealth 10
        // with 0.076.
        Assert.InRange(SeedsOn20WhereTheRaidersSightTheScouts(scoutStealth: 1), 13, 20);
        Assert.InRange(SeedsOn20WhereTheRaidersSightTheScouts(scoutStealth: 10), 0, 6);
    }

    [Fact]
    public void AnArmysSightingOfACompanyTeachesItsFactionAndIsKnownOnlyToIt()
    {
        var run = Enumerable.Range(1, 20)
            .Select(seed => ScoutsUnderWatch(scoutStealth: 1, (ulong)seed))
            .First(r => r.BeliefsOf("east").WhereIsCompany("scouts") is not null);

        Assert.Equal(new AtPlace("brookend"), run.BeliefsOf("east").WhereIsCompany("scouts")!.Position);
        Assert.Equal(new AtPlace("brookend"), run.BeliefsOf("east").WhereIs("scout")?.Position);
        var entry = Assert.Single(run.Chronicle.Entries, e => e.Text == "23 September 3018: The raiders sight The scouts at Brookend.");
        Assert.Equal(["east"], entry.KnownTo);
    }

    [Fact]
    public void ASlowArmyOnARouteIsSeenByHowManyTravelDaysItHasCovered()
    {
        // At a march pace of 2, after one day the raiders have covered half a travel day of the 1.5 to Brookend, so are
        // a whole travel day out, beyond the guard's reach of half a day; after two days they are half a day out.
        var run = Run.Start(
            Load(Json(armies: [Army("guard", "west", "brookend"), Army("raiders", "east", "ashford", marchPace: 2, goes: "brookend")], reach: 0.5m)),
            seed: 1);

        run.SimulateTick();
        Assert.Null(run.BeliefsOf("west").WhereIsArmy("raiders"));

        run.SimulateTick();
        Assert.Equal(new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 2), run.BeliefsOf("west").WhereIsArmy("raiders")?.Position);
    }

    [Fact]
    public void ASightingOfAnArmyThatIsNewsGetsAnEntryKnownOnlyToTheSightingFaction()
    {
        // The raiders are seen on the way on the first day and at Brookend on the second; on the third they stay there,
        // which is no news.
        var run = Run.Start(
            Load(Json(
                armies: [Army("raiders", "east", "ashford", strength: 2000, goes: "brookend")],
                scouts: new Scouts("west", "brookend", Stealth: 10),
                reach: 1)),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(
            [
                "23 September 3018: The scouts sight The raiders, 2000 strong, between Ashford and Brookend. [west]",
                "24 September 3018: The scouts sight The raiders, 2000 strong, at Brookend. [west]",
            ],
            run.Chronicle.Entries.Where(e => e.Text.Contains("The scouts sight", StringComparison.Ordinal)).Select(e => $"{e.Text} [{string.Join(", ", e.KnownTo)}]"));
        Assert.Equal(2, run.BeliefsOf("west").WhereIsArmy("raiders")?.Tick);
    }

    [Fact]
    public void TheArmyDetectionBonusComesFromTheBattlesSection()
    {
        // Without the bonus, scouts with perception 1 sight an army (stealth 5) with 0.12.
        int seen = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(
                Load(Json(
                    armies: [Army("raiders", "east", "ashford", goes: "brookend")],
                    scouts: new Scouts("west", "brookend", Perception: 1, Stealth: 10),
                    reach: 1,
                    battles: """{ "armyDetectionBonus": 0 }""")),
                seed);
            run.SimulateTick();
            seen += run.BeliefsOf("west").WhereIsArmy("raiders") is null ? 0 : 1;
        }

        Assert.InRange(seen, 0, 7);
    }

    private static int SeedsOn20WhereTheRaidersSightTheScouts(int scoutStealth) =>
        Enumerable.Range(1, 20).Count(seed => ScoutsUnderWatch(scoutStealth, (ulong)seed).BeliefsOf("east").WhereIsCompany("scouts") is not null);

    /// <summary>
    /// The raiders march a day from Ashford towards the scouts at Brookend, so end it half a travel day out, within the
    /// reach of 1.
    /// </summary>
    private static Run ScoutsUnderWatch(int scoutStealth, ulong seed)
    {
        var run = Run.Start(
            Load(Json(
                armies: [Army("raiders", "east", "ashford", goes: "brookend")],
                scouts: new Scouts("west", "brookend", Perception: 1, Stealth: scoutStealth),
                reach: 1)),
            seed);
        run.SimulateTick();
        return run;
    }
}
