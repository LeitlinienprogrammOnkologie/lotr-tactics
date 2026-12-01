using LotrTactics.Core.Batches;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Batches;

/// <summary>
/// What decides a battle, tallied over a batch (spec "Batch report and CLI"): for each place, how many runs saw it change
/// owner, and for each army, how many runs saw it retreat, rout or be destroyed, each with the first seed to replay.
/// </summary>
public class BatchArmyTallyTests
{
    [Fact]
    public void ABatchCountsTheRunsInWhichEachPlaceChangedOwnerInMapOrder()
    {
        // Every run, the raiders take Brookend on the first day; the guard arrive on the second, destroy them (without
        // noise, at a casualty rate of 0.5, the guard's 800 effective strength kills all 300 raiders in one round) and
        // take Brookend back. Brookend changes owner twice in each run, but counts once per run.
        var report = Batch.Complete(Retaken(), new SeedRange(First: 4, Count: 6));

        Assert.Equal(
            [
                new PlaceCaptureTally("ashford", "Ashford", Runs: 0, FirstSeed: null),
                new PlaceCaptureTally("brookend", "Brookend", Runs: 6, FirstSeed: 4),
                new PlaceCaptureTally("coldwell", "Coldwell", Runs: 0, FirstSeed: null),
                new PlaceCaptureTally("dunmere", "Dunmere", Runs: 0, FirstSeed: null),
            ],
            report.Captures);
    }

    [Fact]
    public void ABatchCountsTheRunsInWhichEachArmyWasBrokenInScenarioOrder()
    {
        var report = Batch.Complete(Retaken(), new SeedRange(First: 4, Count: 6));

        Assert.Equal(
            [
                new BrokenArmyTally("guard", "The guard", Runs: 0, FirstSeed: null),
                new BrokenArmyTally("raiders", "The raiders", Runs: 6, FirstSeed: 4),
                new BrokenArmyTally("herders", "The herders", Runs: 0, FirstSeed: null),
            ],
            report.BrokenArmies);
    }

    [Fact]
    public void EachTallyNamesTheFirstSeedInTheRangeWhoseRunSawItSoThatRunCanBeReplayed()
    {
        // The guard and the raiders are evenly matched at Brookend, which the West owns, and the noise is high, so which
        // side breaks first, and whether Brookend falls, differs from seed to seed.
        var scenario = Load(Json(
            armies: [Army("guard", "west", "brookend", strength: 1000), Army("raiders", "east", "brookend", strength: 1000)],
            places: [Place("brookend", owner: "west")],
            battles: BattleSection(casualtyRate: 0.2, noise: 1, breakThreshold: 30, routThreshold: 10)));
        var seeds = new SeedRange(First: 21, Count: 40);

        var report = Batch.Complete(scenario, seeds);

        var runs = seeds.InOrder().Select(seed => Run.Complete(scenario, seed)).ToList();
        var brookend = report.Captures.Single(c => c.Place == "brookend");
        var taken = runs.Where(r => r.Captures.Any(c => c.Place == "brookend")).ToList();
        Assert.InRange(taken.Count, 1, seeds.Count - 1);
        Assert.Equal((taken.Count, taken[0].Seed), (brookend.Runs, brookend.FirstSeed));
        Assert.All(report.BrokenArmies, army =>
        {
            var broken = runs.Where(r => r.BrokenArmies.Any(b => b.Army == army.Army)).ToList();
            Assert.InRange(broken.Count, 1, seeds.Count - 1);
            Assert.Equal((broken.Count, broken[0].Seed), (army.Runs, army.FirstSeed));
        });
    }

    [Fact]
    public void AnArmyAnAnchorRemovesCountsAsBrokenAndIsAlsoCountedApartAsRemoved()
    {
        // The forest takes the raiders on the first day of every run, while they stand at Coldwell.
        var scenario = Load(TestScenario.WithAnchors(
            Json(armies: [Army("guard", "west", "ashford"), Army("raiders", "east", "coldwell")]).Replace(
                "\"templates\": {",
                """
                "templates": {
                    "armyRemoved": "{date}: {army} are gone.",
                    "effectSkipped": "{date}: {anchor} passes {subject} by.",
                """,
                StringComparison.Ordinal),
            """
            {
              "id": "forest", "name": "The forest", "probability": 1,
              "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
              "effects": [ { "kind": "removeArmy", "army": "raiders" } ],
              "template": "{date}: the forest."
            }
            """));

        var report = Batch.Complete(scenario, new SeedRange(First: 5, Count: 3));

        Assert.Equal(
            [
                new BrokenArmyTally("guard", "The guard", Runs: 0, FirstSeed: null),
                new BrokenArmyTally("raiders", "The raiders", Runs: 3, FirstSeed: 5) { Removed = 3 },
            ],
            report.BrokenArmies);
    }

    [Fact]
    public void AnArmyAnAnchorAddsIsTalliedAfterTheScenariosArmies()
    {
        // The anchor adds the reinforcements at Coldwell on the first day; nobody fights.
        var scenario = Load(TestScenario.WithAnchors(
            Json(armies: [Army("guard", "west", "ashford")]).Replace(
                "\"templates\": {",
                """
                "templates": {
                    "armyAppears": "{date}: {army} appear at {place}.",
                    "effectSkipped": "{date}: {anchor} passes {subject} by.",
                """,
                StringComparison.Ordinal),
            $$"""
            {
              "id": "muster", "name": "The muster", "probability": 1,
              "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
              "effects": [ { "kind": "addArmy", "army": {{Army("reinforcements", "west", "coldwell")}} } ],
              "template": "{date}: the muster."
            }
            """));

        var report = Batch.Complete(scenario, new SeedRange(First: 1, Count: 3));

        Assert.Equal(
            [new BrokenArmyTally("guard", "The guard", Runs: 0, FirstSeed: null), new BrokenArmyTally("reinforcements", "The reinforcements", Runs: 0, FirstSeed: null)],
            report.BrokenArmies);
    }

    /// <summary>
    /// The raiders (east, 300) hold unowned Brookend; the guard (west, 1000) march on it from Ashford, a day and a half
    /// away; the herders (neutral) stand at Coldwell.
    /// </summary>
    private static Scenario Retaken() =>
        Load(Json(
            armies:
            [
                Army("guard", "west", "ashford", strength: 1000, goes: "brookend"),
                Army("raiders", "east", "brookend", strength: 300),
                Army("herders", "hillfolk", "coldwell"),
            ],
            battles: BattleSection(casualtyRate: 0.5, noise: 0)));
}
