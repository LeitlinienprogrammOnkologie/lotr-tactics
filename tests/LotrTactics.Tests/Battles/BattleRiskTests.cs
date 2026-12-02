using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// Battles put characters at risk, as encounters do (spec "Battles"; design §9). Each day, every active character at a
/// battle whose side has an army there makes a risk contest of their prowess against the <c>battles.battleDanger</c>,
/// scaled by the enemy's strength advantage: from nothing against no enemy to twice the danger against an enemy with no
/// one to face it. Losing it, a second contest of that danger against their prowess decides whether they are taken alive
/// by the enemy or killed.
/// </summary>
public class BattleRiskTests
{
    [Fact]
    public void AnOutmatchedCharacterAtABattleIsMostlyTakenOrKilledAndTheChronicleSaysWhich()
    {
        // The horde, 5000 strong, faces the guard's 100 and the squire (prowess 1): at a danger of 4 the squire faces
        // nearly 8, and comes through a day only about once in thirty (0.032).
        var scenario = Load(JsonWithPeople(
            [Army("guard", "west", "ashford", strength: 100), Army("horde", "east", "ashford", strength: 5000)],
            [new Person("squire", "west", "ashford", Prowess: 1)],
            battles: """{ "battleDanger": 4 }"""));

        int fallen = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            if (run.StateOf("squire") == CharacterState.Active)
            {
                continue;
            }

            fallen++;
            var change = Assert.Single(run.StateChanges);
            Assert.Equal(("squire", CharacterState.Active, 0), (change.Character, change.From, change.Tick));
            string entry = change.To == CharacterState.Killed
                ? "23 September 3018: The squire falls fighting The horde at Ashford."
                : "23 September 3018: The squire is taken by The horde at Ashford.";
            Assert.Contains(run.Chronicle.Entries, e => e.Text == entry);
        }

        Assert.InRange(fallen, 17, 20);
    }

    [Fact]
    public void AStrongCharacterFacingAWeakEnemyNearlyAlwaysComesThrough()
    {
        // The champion (prowess 10) stands with the host's 5000 against the raiders' 100: at a danger of 4 they face
        // about 0.16, and come through a day 993 times in 1000.
        var scenario = Load(JsonWithPeople(
            [Army("host", "west", "ashford", strength: 5000), Army("raiders", "east", "ashford", strength: 100)],
            [new Person("champion", "west", "ashford", Prowess: 10)],
            battles: """{ "battleDanger": 4 }"""));

        int fallen = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            fallen += run.StateOf("champion") == CharacterState.Active ? 0 : 1;
        }

        Assert.InRange(fallen, 0, 1);
    }

    [Fact]
    public void OneTakenByALedArmyTravelsAsACaptiveInItsLeadersCompany()
    {
        // At a danger of 10 the squire (prowess 1) faces nearly 20 and is always taken. The warlord, at the head of the
        // horde, faces under 0.4 and nearly always comes through (0.99); the squire's stealth of 1 against his perception
        // of 10 makes an escape all but hopeless (0.011 a day).
        var scenario = Load(JsonWithPeople(
            [Army("guard", "west", "ashford", strength: 100), Led(Army("horde", "east", "ashford", strength: 5000), "warlord")],
            [new Person("squire", "west", "ashford", Prowess: 1, Stealth: 1), new Person("warlord", "east", "ashford", Prowess: 10)],
            battles: """{ "battleDanger": 10 }"""));

        int held = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTicks(3);
            if (run.StateOf("warlord") != CharacterState.Active)
            {
                continue;
            }

            held++;
            var taken = Assert.Single(run.StateChanges, c => c.Character == "squire");
            Assert.Equal((CharacterState.Subdued, "warlord"), (taken.To, taken.By));
            Assert.Equal(CharacterState.Subdued, run.StateOf("squire"));
            Assert.Equal(["warlord", "squire"], run.Companies.Single(c => c.Has("squire")).Members);
            Assert.Contains(run.Chronicle.Entries, e => e.Text == "23 September 3018: The squire is taken by The horde at Ashford.");
        }

        Assert.InRange(held, 18, 20);
    }

    [Fact]
    public void OneTakenByAnArmyWithoutALeaderIsHeldByItWhereItStandsAndMustWinAnEscapeContest()
    {
        // The squire is always taken, by the horde, which has no leader: they are held at Ashford. Their stealth of 1
        // against the horde's perception, 5 as an army has no ratings, gets them away only 0.12 of the days.
        var scenario = Load(JsonWithPeople(
            [Army("guard", "west", "ashford", strength: 100), Army("horde", "east", "ashford", strength: 5000)],
            [new Person("squire", "west", "ashford", Prowess: 1, Stealth: 1)],
            battles: """{ "battleDanger": 10 }"""));

        int escaped = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            var taken = Assert.Single(run.StateChanges);
            Assert.Equal((CharacterState.Subdued, "horde"), (taken.To, taken.By));
            Assert.Equal(new AtPlace("ashford"), run.Companies.Single(c => c.Has("squire")).Position);

            run.SimulateTick();
            escaped += run.StateOf("squire") == CharacterState.Active ? 1 : 0;
        }

        Assert.InRange(escaped, 0, 6);
    }

    [Fact]
    public void ACaptiveGetsAwayWithoutAContestOnceTheArmyHoldingThemIsGone()
    {
        // The anchor takes the horde away at the end of the second day; on the third, the squire walks free.
        var scenario = Load(
            JsonWithPeople(
                [Army("guard", "west", "ashford", strength: 100), Army("horde", "east", "ashford", strength: 5000)],
                [new Person("squire", "west", "ashford", Prowess: 1, Stealth: 1)],
                battles: """{ "battleDanger": 10 }""").Replace(
                "\"start\": \"{date}: the run starts.\",", "\"start\": \"{date}: the run starts.\", \"armyRemoved\": \"{date}: {army} are gone.\",", StringComparison.Ordinal),
            Runs.EffectScenario.Anchor(
                "forest", """{ "kind": "removeArmy", "army": "horde" }""", """{ "kind": "dateWindow", "from": "24 September 3018" }"""));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTicks(3);

            Assert.Equal(CharacterState.Active, run.StateOf("squire"));
            Assert.Contains(run.Chronicle.Entries, e => e.Text.EndsWith("The squire gets away from The horde.", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void ACharacterMakesOneRiskContestADayHoweverManyEnemyArmiesStandAgainstThem()
    {
        // Two hordes of 2500 are as strong as one of 5000, so the squire, facing them, fares exactly as against the one,
        // seed by seed: one contest a day, not one for each army.
        Person[] squire = [new("squire", "west", "ashford", Prowess: 5)];
        var one = Load(JsonWithPeople([Army("guard", "west", "ashford", strength: 2000), Army("horde", "east", "ashford", strength: 5000)], squire));
        var two = Load(JsonWithPeople(
            [Army("guard", "west", "ashford", strength: 2000), Army("horde", "east", "ashford", strength: 2500), Army("rabble", "east", "ashford", strength: 2500)],
            squire));

        var fates = new List<CharacterState>();
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var against1 = Run.Start(one, seed);
            var against2 = Run.Start(two, seed);
            against1.SimulateTick();
            against2.SimulateTick();

            Assert.Equal(against1.StateOf("squire"), against2.StateOf("squire"));
            Assert.True(against2.StateChanges.Count <= 1);
            fates.Add(against2.StateOf("squire"));
        }

        Assert.Contains(CharacterState.Active, fates);
        Assert.Contains(fates, f => f != CharacterState.Active);
    }

    [Fact]
    public void ACharacterInABattleThatDayTakesPartInNoEncounter()
    {
        // The squire (stealth 1) stands alone beside the horde, which overruns them unless they slip away (0.12); at a
        // danger of 0 they nearly always come through (0.993). The hunter waits at Ashford hunting them and spots them
        // nearly always (perception 10 against stealth 1, 0.989), so without the horde falls upon them nearly every
        // time. With it, only on the days the squire slipped away.
        Person[] people = [new("squire", "west", "ashford", Prowess: 10, Stealth: 1), new("hunter", "east", "ashford", Prowess: 10, Goes: "ashford", Hunts: "squire")];
        var withHorde = Load(JsonWithPeople([Army("horde", "east", "ashford", strength: 5000)], people, battles: """{ "battleDanger": 0 }"""));
        var without = Load(JsonWithPeople([], people, battles: """{ "battleDanger": 0 }"""));

        Assert.InRange(EncountersOnTheFirstDay(without), 18, 20);
        Assert.InRange(EncountersOnTheFirstDay(withHorde), 0, 6);

        static int EncountersOnTheFirstDay(Core.Scenarios.Scenario scenario)
        {
            int encounters = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var run = Run.Start(scenario, seed);
                run.SimulateTick();
                encounters += run.Chronicle.Entries.Any(e => e.Text.Contains("fall upon", StringComparison.Ordinal)) ? 1 : 0;
            }

            return encounters;
        }
    }

    [Fact]
    public void TheWallsShieldTheGarrisonsCharactersAsTheyShieldItsArmiesButNotTheBesiegers()
    {
        // Ashford's fortifications of 4, at a fortifications factor of 2.5, divide the garrison's danger by 1 + 2.5 * 4
        // = 11, as they divide its casualties. Outnumbered fifty to one at a danger of 4, the squire (prowess 5) faces
        // nearly 8 in the open and falls about four days in five (0.80); on the walls he faces about 0.7 and falls about
        // one day in ten (0.095). The raider (prowess 5), besieging the same walls against fifty times his side's
        // strength, gets no such shelter.
        string Json(string? owner, int fortifications) => JsonWithPeople(
            [Army("guard", "west", "ashford", strength: 100), Army("horde", "east", "ashford", strength: 5000),
             Army("host", "west", "brookend", strength: 5000), Army("raiders", "east", "brookend", strength: 100)],
            [new Person("squire", "west", "ashford"), new Person("raider", "east", "brookend")],
            battles: """{ "battleDanger": 4, "fortificationsFactor": 2.5 }""",
            places: [Place("ashford", owner: owner, fortifications: fortifications), Place("brookend", owner: "west", fortifications: fortifications)]);
        var open = Load(Json(owner: null, fortifications: 0));
        var walled = Load(Json(owner: "west", fortifications: 4));

        int fallenInTheOpen = 0, fallenOnTheWalls = 0, raidersFallen = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var inTheOpen = Run.Start(open, seed);
            inTheOpen.SimulateTick();
            var onTheWalls = Run.Start(walled, seed);
            onTheWalls.SimulateTick();

            fallenInTheOpen += inTheOpen.StateOf("squire") == CharacterState.Active ? 0 : 1;
            fallenOnTheWalls += onTheWalls.StateOf("squire") == CharacterState.Active ? 0 : 1;
            raidersFallen += onTheWalls.StateOf("raider") == CharacterState.Active ? 0 : 1;
        }

        Assert.InRange(fallenInTheOpen, 11, 20);
        Assert.InRange(fallenOnTheWalls, 0, 6);
        Assert.InRange(raidersFallen, 11, 20);
    }

    [Fact]
    public void ACharacterLostInBattleFeedsTheEndingRuleAsAnyChangeOfStateDoes()
    {
        // The squire, the good side's only character, always falls at a danger of 10; with a last stand of 0 days, the
        // evil side, the warlord far off at Dunmere, wins on that same day.
        string json = JsonWithPeople(
            [Army("guard", "west", "ashford", strength: 100), Army("horde", "east", "ashford", strength: 5000)],
            [new Person("squire", "west", "ashford", Prowess: 1), new Person("warlord", "east", "dunmere")],
            battles: """{ "battleDanger": 10 }""").Replace(
            "\"endConditions\": [",
            """
            "endingRule": { "lastStandDays": 0, "templates": { "draw": "{date}: no one wins." } },
            "endConditions": [
            """,
            StringComparison.Ordinal);
        json = TestScenario.Replace(json, TestScenario.Sides, TestScenario.SidesJson(goodWins: true, evilWins: true));

        var run = Run.Start(Load(json), seed: 1);
        run.SimulateTick();

        Assert.NotEqual(CharacterState.Active, run.StateOf("squire"));
        Assert.Equal(0, run.LastStandOf(TestSides.Good));
        Assert.Equal("evil-wins", run.EndedBy);
        Assert.Equal("23 September 3018: the evil side wins.", run.Chronicle.Entries[^1].Text);
    }
}
