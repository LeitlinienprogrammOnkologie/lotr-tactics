using LotrTactics.Core.Runs;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.Sway;
using static LotrTactics.Tests.Scenarios.ThreeSides;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// The sides in a run's snapshot (spec "Reports and snapshot"): the scenario's sides, with their ids and names, the
/// hostile pairs as they stand now, and each faction's disposition toward each side. The scenario is the
/// <see cref="ThreeSideScenario"/>: the sun and the moon allied, the storm hostile to both, the west leaning +80 toward
/// the sun, the east +80 toward the storm and the woodfolk toward none.
/// </summary>
public class SidesSnapshotTests
{
    [Fact]
    public void ASnapshotHoldsTheScenariosSidesInDeclarationOrderWithTheirIdsAndNames()
    {
        var run = Run.Start(SwayScenario.Load(ThreeSideScenario.Json()), seed: 1);

        Assert.Equal(
            [new SideSnapshot("sun", "the Sun"), new SideSnapshot("moon", "the Moon"), new SideSnapshot("storm", "the Storm")],
            run.Snapshot().Sides);
    }

    [Fact]
    public void ASnapshotHoldsTheHostilePairsAsTheyStandNow()
    {
        // The sun and the moon fall out on 24 September.
        var run = Run.Start(
            SwayScenario.Load(
                WithHostilityTemplates(ThreeSideScenario.Json()),
                SwayScenario.Anchor("falling-out", SetHostility("sun", "moon", hostile: true), day: 24)),
            seed: 1);

        Assert.Equal([["sun", "storm"], ["moon", "storm"]], run.Snapshot().Hostility);

        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal([["sun", "storm"], ["moon", "storm"], ["sun", "moon"]], run.Snapshot().Hostility);
    }

    [Fact]
    public void ASnapshotHoldsEachFactionsDispositionTowardEachSideInDeclarationOrder()
    {
        // On the first day the woodfolk move 30 toward the moon, so 30 away from the storm, hostile to it.
        var run = Run.Start(
            SwayScenario.Load(
                ThreeSideScenario.Json(west: """{ "sun": 80, "moon": 65 }"""),
                SwayScenario.Anchor("stirring", ThreeSideScenario.ShiftToward(SwayScenario.Woodfolk, "moon", 30))),
            seed: 1);
        run.SimulateTick();

        var factions = run.Snapshot().Factions;

        Assert.Equal(
            [
                ("west", "sun", [("sun", 80), ("moon", 65), ("storm", 0)]),
                ("east", "storm", [("sun", 0), ("moon", 0), ("storm", 80)]),
                ("woodfolk", "neutral", [("sun", 0), ("moon", 30), ("storm", -30)]),
            ],
            factions.Select(f => (f.Id, f.Side, f.Dispositions.Select(d => (d.Side, d.Disposition)).ToList())));
    }

    /// <summary>
    /// A faction's leaning is its dispositions toward each side, and no one number toward the first side, which stands for
    /// both only where two sides are hostile to each other (milestone 4's leftover, closed by milestone 5's ticket 30).
    /// </summary>
    [Fact]
    public void ASnapshotGivesAFactionsLeaningOnlyAsItsDispositionTowardEachSide()
    {
        var run = Run.Start(SwayScenario.Load(ThreeSideScenario.Json()), seed: 1);

        var factions = System.Text.Json.Nodes.JsonNode.Parse(RunJson.Write(run.Snapshot()))!["factions"]!.AsArray();

        Assert.All(factions, f => Assert.Equal(["id", "name", "side", "dispositions", "leader"], f!.AsObject().Select(p => p.Key)));
    }

    /// <summary>
    /// Each character's side now (<see cref="Run.SideOf"/>): their faction's, or for one in no faction their own, so a viewer
    /// can tell what side a character in no faction is on. In the Ember War, Pell the lampwright is in no faction and
    /// neutral until the Cinder Lamp spends his will and turns him to the Ashen Horde (milestone 4's leftover, closed by
    /// milestone 5's ticket 30).
    /// </summary>
    [Fact]
    public void ASnapshotHoldsEachCharactersSideNowAndThatOfOneInNoFactionTurnedByAnItem()
    {
        var start = Run.Start(InventedWorld.EmberWar.Scenario, seed: 1);
        var turned = InventedWorld.EmberWar.PlayUntil(r => r.StateOf("pell") == Core.Characters.CharacterState.Corrupted);

        Assert.Equal((null, "neutral"), Pell(start.Snapshot()));
        Assert.Equal((null, "ashen"), Pell(turned.Snapshot()));
        Assert.All(
            [start, turned],
            run => Assert.Equal(
                run.Scenario.Characters.Select(c => (c.Id, run.SideOf(c.Id).Id)),
                run.Snapshot().Characters.Select(c => (c.Id, c.Side))));
        Assert.Equal(
            "ashen",
            System.Text.Json.Nodes.JsonNode.Parse(RunJson.Write(turned.Snapshot()))!["characters"]!.AsArray()
                .Single(c => c!["id"]!.GetValue<string>() == "pell")!["side"]!.GetValue<string>());

        static (string? Faction, string Side) Pell(RunSnapshot snapshot) =>
            snapshot.Characters.Where(c => c.Id == "pell").Select(c => (c.Faction, c.Side)).Single();
    }

    [Fact]
    public void ASnapshotWithManySidesReadsBackAsItWasWritten()
    {
        var run = Run.Start(
            SwayScenario.Load(
                WithHostilityTemplates(ThreeSideScenario.Json()),
                SwayScenario.Anchor("falling-out", SetHostility("sun", "moon", hostile: true)),
                SwayScenario.Anchor("stirring", ThreeSideScenario.ShiftToward(SwayScenario.Woodfolk, "moon", 30), day: 25)),
            seed: 1);

        while (true)
        {
            var snapshot = run.Snapshot();

            Assert.Equivalent(snapshot, RunJson.ReadSnapshot(RunJson.Write(snapshot)), strict: true);
            if (run.IsOver)
            {
                break;
            }

            run.SimulateTick();
        }
    }
}
