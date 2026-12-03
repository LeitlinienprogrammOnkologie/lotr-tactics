using LotrTactics.Core.Characters;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;
using static LotrTactics.Tests.Battles.RetreatAndRoutTests;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// Armies fight along the lines of hostility, among any number of sides (spec "What reads hostility"). Here the West
/// stands for the realm and the South for its allies, who are not hostile to each other, and the East for the horde,
/// hostile to both (<see cref="ThreeSides"/>). In a round, each side's strike is split among the hostile sides present in
/// proportion to their effective strength, and a side's losses are the sum of what is aimed at it.
/// </summary>
public class WarAmongManySidesTests
{
    [Fact]
    public void EachSidesStrikeIsSplitAmongTheHostileSidesPresentByTheirEffectiveStrength()
    {
        // Without noise, at a casualty rate of 0.1 and 100 morale lost for the whole strength: the realm's guard strike
        // with 1500 at half morale, 750, the allies' spears with 500 and the horde with 2000. The horde's strike of 200 is
        // split 750 to 500 between the realm and the allies: the guard lose 120 of 1500, falling to 50 - 100 * 120/1500 =
        // 42 morale, and the spears 80 of 500, falling to 84. The horde take both strikes, 75 + 50 = 125 of 2000, and fall
        // to 93.75 morale.
        var run = Run.Start(
            Load(ThreeSides.Armies(Json(
                armies:
                [
                    Army("guard", "west", "ashford", strength: 1500, morale: 50),
                    Army("spears", "south", "ashford", strength: 500, morale: 100),
                    Army("horde", "east", "ashford", strength: 2000, morale: 100),
                ],
                battles: BattleSection(casualtyRate: 0.1, noise: 0, moraleLoss: 100)))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [("guard", 1380, 42.0), ("spears", 420, 84.0), ("horde", 1875, 93.75)],
            run.Armies.Select(a => (a.Id, a.Strength, Math.Round(a.Morale, 2))));
    }

    [Fact]
    public void TheBattlesEndTellsEachSidesLossesAndAPlaceNoOneOwnsGoesToNoOneWhileAlliesHoldItTogether()
    {
        // Without noise, at a casualty rate of 0.5: the horde's strike of 50 falls evenly on the guard and the spears, 25
        // each, and the guard's and the spears' strikes of 500 each destroy the horde in the first round. Neither the realm
        // nor the allies hold Ashford alone, so neither takes it.
        var run = Run.Start(
            Load(ThreeSides.Armies(Json(
                armies:
                [
                    Army("guard", "west", "ashford", strength: 1000, morale: 100),
                    Army("spears", "south", "ashford", strength: 1000, morale: 100),
                    Army("horde", "east", "ashford", strength: 100, morale: 100),
                ],
                battles: BattleSection(casualtyRate: 0.5, noise: 0, moraleLoss: 100)))),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal([("guard", 975), ("spears", 975)], run.Armies.Select(a => (a.Id, a.Strength)));
        Assert.Null(run.OwnerOf("ashford"));
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, south, hillfolk]",
                "23 September 3018: battle is joined at Ashford. [west, east, south]",
                "23 September 3018: The horde are destroyed at Ashford. [west, east, south]",
                "23 September 3018: the battle at Ashford ends after 1 days; the realm lost 25, the allies 25 and the horde 100. [west, east, south]",
            ],
            KnownWithoutSightings(run));
    }

    [Fact]
    public void ArmiesOfAlliedSidesStandTogetherWithoutFighting()
    {
        var run = Run.Start(
            Load(ThreeSides.Armies(Json(
                armies: [Army("guard", "west", "ashford", strength: 1000), Army("spears", "south", "ashford", strength: 500)],
                places: [Place("ashford", owner: "west", fortifications: 2)]))),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal([("guard", 1000, 80.0), ("spears", 500, 80.0)], run.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        Assert.Equal("west", run.OwnerOf("ashford"));
        Assert.Equal(["23 September 3018: the run starts."], run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ABrokenArmyMayRetreatWhereAnAlliedArmyStandsButNotWhereAHostileOneDoes()
    {
        // Without noise, at a casualty rate of 0.5, the guard lose 500 of 600 to the raiders at Brookend and break. The
        // pickets of the horde bar the shorter road to Coldwell, but the spears of the allies don't bar the road to
        // Ashford.
        var run = Run.Start(
            Load(ThreeSides.Armies(Json(
                armies:
                [
                    Army("guard", "west", "brookend", strength: 600, morale: 100),
                    Army("raiders", "east", "brookend", strength: 1000, morale: 100),
                    Army("pickets", "east", "coldwell", strength: 50),
                    Army("spears", "south", "ashford", strength: 50),
                ],
                battles: BattleSection(casualtyRate: 0.5, noise: 0, breakThreshold: 30, routThreshold: 10)))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal("on the way to ashford", Where(run.Armies.Single(a => a.Id == "guard")));
        Assert.Contains("23 September 3018: The guard fall back from Brookend to Ashford. [west, east]", KnownWithoutSightings(run));
    }

    [Theory]
    [InlineData("spears", "south", "The South")]
    [InlineData("riders", "west", "The West")]
    public void APlaceIsTakenFromItsOwnerByTheFirstArmyOfASideHostileToTheOwnersInScenarioOrder(string first, string faction, string name)
    {
        // The horde own Dunmere and have no army there. The riders of the realm and the spears of their allies both
        // stand there, and both sides are hostile to the horde's, so whichever army comes first in the scenario takes it.
        string riders = Army("riders", "west", "dunmere");
        string spears = Army("spears", "south", "dunmere");
        var run = Run.Start(
            Load(ThreeSides.Armies(Json(
                armies: first == "spears" ? [spears, riders] : [riders, spears],
                places: [Place("dunmere", owner: "east")]))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(faction, run.OwnerOf("dunmere"));
        Assert.Equal([new Capture("dunmere", "east", faction, first, 0)], run.Captures);
        Assert.Contains($"23 September 3018: The {first} take Dunmere for {name}.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void AnAlliesArmyTakesNothingFromThoseItIsNotHostileTo()
    {
        // The realm own Dunmere, with no army there. The spears of their allies stand there and take nothing.
        var run = Run.Start(
            Load(ThreeSides.Armies(Json(armies: [Army("spears", "south", "dunmere")], places: [Place("dunmere", owner: "west")]))),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal("west", run.OwnerOf("dunmere"));
        Assert.Empty(run.Captures);
    }

    [Fact]
    public void ACharacterBesideAnAlliedArmyIsNotOverrunAndFacesOnlyTheHostileShareOfTheStrengthThere()
    {
        // The champion of the realm (prowess 8, stealth 1) stands with the allies' host of 5000 against the horde's
        // raiders, 100 strong: at a danger of 10 they face 10 * 2 * 100/5100, about 0.39, and come through a day 978
        // times in 1000. Alone with the raiders they would be overrun and face 20, slipping away only 12 times in 100.
        var scenario = Load(ThreeSides.Armies(
            JsonWithPeople(
                [Army("host", "south", "ashford", strength: 5000), Army("raiders", "east", "ashford", strength: 100)],
                [new Person("champion", "west", "ashford", Prowess: 8, Stealth: 1)],
                battles: """{ "battleDanger": 10 }"""),
            []));

        int fallen = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            fallen += run.StateOf("champion") == CharacterState.Active ? 0 : 1;
        }

        Assert.InRange(fallen, 0, 2);
    }

    [Fact]
    public void AnArmyAtPeaceWithTheEnemyTooChangesNothingForACompanyOverrunBesideIt()
    {
        // The envoy of the realm (stealth 10) mostly slips away from the horde's raiders. The south's host is at peace with
        // both, so it would not fight for the envoy, who is overrun and slips away, or falls, exactly as if it were not there.
        int fallen = 0;
        for (ulong seed = 1; seed <= 200; seed++)
        {
            var (alone, beside) = (Play(seed, []), Play(seed, [Army("host", "south", "ashford", strength: 100)]));
            Assert.Equal(alone, beside);
            fallen += alone == CharacterState.Active ? 0 : 1;
        }

        Assert.InRange(fallen, 1, 50);

        static CharacterState Play(ulong seed, string[] idle)
        {
            string json = ThreeSides.Armies(
                JsonWithPeople(
                    [Army("raiders", "east", "ashford", strength: 100), .. idle],
                    [new Person("envoy", "west", "ashford", Prowess: 5, Stealth: 10)],
                    battles: """{ "battleDanger": 5 }"""),
                []);
            json = TestScenario.Replace(json, """[ ["realm", "horde"], ["ally", "horde"] ]""", """[ ["realm", "horde"] ]""");
            var run = Run.Start(Load(json), seed);
            run.SimulateTick();
            return run.StateOf("envoy");
        }
    }

    [Fact]
    public void ACompanyBesideAnAlliedArmyAloneIsNeverAtRisk()
    {
        // At a danger of 10 anyone at risk would fall.
        var scenario = Load(ThreeSides.Armies(
            JsonWithPeople(
                [Army("host", "south", "brookend", strength: 5000)],
                [new Person("wanderer", "west", "brookend", Stealth: 1)],
                battles: """{ "battleDanger": 10 }"""),
            []));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            Assert.Empty(run.StateChanges);
        }
    }

    [Fact]
    public void ArmiesSightOnlyArmiesOfHostileSides()
    {
        // The guard of the realm and the spears of its allies stand together at Brookend, and after a day's march the
        // raiders of the horde are half a travel day out, within reach. An army searching an army finds it 0.99995 of the
        // time.
        var run = Run.Start(
            Load(ThreeSides.Armies(Json(
                armies:
                [
                    Army("guard", "west", "brookend"),
                    Army("spears", "south", "brookend"),
                    Army("raiders", "east", "ashford", goes: "brookend"),
                ],
                reach: 1))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(["raiders"], run.BeliefsOf("west").Armies.Keys);
        Assert.Equal(["raiders"], run.BeliefsOf("south").Armies.Keys);
        Assert.Equal(["guard", "spears"], run.BeliefsOf("east").Armies.Keys.Order(StringComparer.Ordinal));
    }
    [Fact]
    public void ABattleHarmsAPlaceOnlyFromTheSidesThatFoughtItNotFromAnAllyWhoWasNotThere()
    {
        // The sun's host and the storm's horde fight at Brookend, which the neutral woodfolk care about; the moon, the
        // sun's ally, has no army there. Away from the sun: the sun -10, the storm +10. Away from the storm: the storm -10,
        // and the sun and the moon, hostile to it, +10. Together only the moon moves. Had the moon harmed them too, it
        // would have stayed at 0 and the storm risen to +10.
        var run = Run.Start(
            Sway.SwayScenario.Load(Sway.SwayScenario.WithSway(
                Sway.ThreeSideScenario.Json(
                    cares: [(Sway.SwayScenario.Woodfolk, ["brookend"])],
                    armies: [Army("host", Sway.SwayScenario.West, "brookend"), Army("horde", Sway.SwayScenario.East, "brookend")]),
                "\"harmShift\": 10")),
            seed: 1);

        run.SimulateTick();

        Assert.Contains(run.Chronicle.Entries, e => e.Text.Contains("Brookend", StringComparison.Ordinal) && e.Text.Contains("battle", StringComparison.Ordinal));
        Assert.Equal((0, 10, 0), Sway.ThreeSideScenario.Leaning(run, Sway.SwayScenario.Woodfolk));
    }
}
