using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>
/// Destroying an item kills the characters bound to it and costs the bound factions' armies morale (design §5, spec
/// "Items"). The scenarios with characters alone are <see cref="EffectScenario"/>s: the walker and the friend wait at
/// Ashford, the rider is at Coldwell and the champion at Dunmere.
/// </summary>
public class BoundTests
{
    private const string Destroy = """{ "kind": "destroyItem", "item": "map" }""";

    [Fact]
    public void TheCharactersBoundToADestroyedItemAreKilledForGoodWhereverTheyAreInTheScenariosOrder()
    {
        // The walker, who holds the map, is at Ashford, the rider at Coldwell and the champion at Dunmere. The scenario
        // lists the rider before the champion, though the item names the champion first.
        var run = Run.Start(Load([BoundMap("champion", "rider")], EffectScenario.Anchor("unmaking", Destroy)), seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [
                new StateChange(0, "rider", CharacterState.Active, CharacterState.Killed, Permanent: true),
                new StateChange(0, "champion", CharacterState.Active, CharacterState.Killed, Permanent: true),
            ],
            run.StateChanges);
        Assert.Equal(["walkers"], run.Companies.Select(c => c.Id));
        Assert.Equal(
            [
                "23 September 3018: unmaking fires.",
                "23 September 3018: The rider dies with the map.",
                "23 September 3018: The champion dies with the map.",
            ],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
    }

    [Fact]
    public void ABoundCharactersDeathIsKnownToThoseWhoKnowOfTheAnchorAndToTheFactionsTheyTravelledWith()
    {
        // The anchor names only the walker, so the travellers know of it. The rider, of the hunters, is alone.
        var run = Run.Start(
            Load(
                [BoundMap("rider")],
                EffectScenario.Anchor("unmaking", """{ "kind": "destroyItem", "item": "map", "holder": "walker" }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            ["23 September 3018: unmaking fires. [travellers]", "23 September 3018: The rider dies with the map. [travellers, hunters]"],
            run.Chronicle.Entries.Skip(1).Select(EncounterTests.Known));
    }

    [Fact]
    public void WhatABoundCharacterCarriedPassesToACompanion()
    {
        var run = Run.Start(
            Load([BoundMap("walker"), ItemScenario.Item("trinket", holder: "walker")], EffectScenario.Anchor("unmaking", Destroy)), seed: 1);

        run.SimulateTick();

        Assert.Equal([new ItemTransfer(0, "trinket", "walker", "friend")], run.ItemTransfers);
        Assert.Equal(
            ["23 September 3018: The walker dies with the map.", "23 September 3018: The friend takes the trinket from The walker."],
            run.Chronicle.Entries.Skip(2).Select(e => e.Text));
    }

    [Fact]
    public void ACompanionWhoDiesWithThemTakesNothingFromThem()
    {
        var run = Run.Start(
            Load([BoundMap("walker", "friend"), ItemScenario.Item("trinket", holder: "walker")], EffectScenario.Anchor("unmaking", Destroy)), seed: 1);

        run.SimulateTick();

        Assert.Equal((CharacterState.Killed, CharacterState.Killed), (run.StateOf("walker"), run.StateOf("friend")));
        Assert.Empty(run.ItemTransfers);
    }

    [Fact]
    public void ACaptiveBoundToTheItemDiesAndOneAlreadyKilledOrGoneForGoodIsLeftAsTheyAre()
    {
        var run = Run.Start(
            Load(
                [BoundMap("walker", "rider", "friend", "champion")],
                EffectScenario.Anchor(
                    "before",
                    """
                    { "kind": "changeState", "character": "walker", "state": "subdued", "byCompanyOf": "rider" },
                    { "kind": "changeState", "character": "friend", "state": "killed", "byCompanyOf": "rider" },
                    { "kind": "changeState", "character": "champion", "state": "gaveUp", "permanent": true }
                    """),
                EffectScenario.Anchor("unmaking", Destroy)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [("walker", CharacterState.Killed), ("rider", CharacterState.Killed)],
            run.StateChanges.Skip(3).Select(c => (c.Character, c.To)));
        Assert.Equal(CharacterState.GaveUp, run.StateOf("champion"));
        Assert.Empty(run.SkippedEffects);
    }

    [Fact]
    public void AnItemThatCannotBeDestroyedWhereItIsBringsNoOneDown()
    {
        // The map can be destroyed only at Dunmere, and the walker is at Ashford.
        string map = TestScenario.Replace(
            BoundMap("rider"), "\"effects\": [ ", """ "effects": [ { "kind": "restrictedDestruction", "place": "dunmere" }, """);
        var run = Run.Start(Load([map], EffectScenario.Anchor("unmaking", Destroy)), seed: 1);

        run.SimulateTick();

        Assert.Single(run.SkippedEffects);
        Assert.Empty(run.StateChanges);
    }

    [Fact]
    public void EveryArmyOfABoundFactionLosesTheMoraleTheDataGivesWithAnEntryForEach()
    {
        // The raiders have less than 60 to lose, and the deserters have none, so nothing happens to them. The riders are
        // of the West, which is not bound.
        var run = StartWithArmies(
            [
                ArmyScenario.Army("riders", "west", "ashford", morale: 80),
                ArmyScenario.Army("raiders", "east", "coldwell", morale: 50),
                ArmyScenario.Army("host", "east", "coldwell", strength: 900, morale: 80),
                ArmyScenario.Army("deserters", "east", "coldwell", morale: 0),
            ]);

        run.SimulateTick();

        Assert.Equal(
            [("riders", 1000, 80.0), ("raiders", 1000, 0.0), ("host", 900, 20.0), ("deserters", 1000, 0.0)],
            run.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        Assert.Equal(
            [
                "23 September 3018: unmaking fires. [west]",
                "23 September 3018: The raiders quail at the end of the seal. [west, east]",
                "23 September 3018: The host quail at the end of the seal. [west, east]",
            ],
            run.Chronicle.Entries.Skip(1).Take(3).Select(EncounterTests.Known));
    }

    [Fact]
    public void AnArmyWhoseMoraleThisBreaksOutsideABattleBreaksOnlyAfterTheNextRoundItFights()
    {
        // Without noise, the riders' first round costs the host a tenth of its strength and 10 morale, and the seal's end
        // the same evening takes 60 of the 70 it has left. Both armies of the East are below the break threshold of 30
        // that night. The garrison, which fights no one, stays so. The host breaks after the second day's round.
        var run = StartWithArmies(
            [
                ArmyScenario.Army("riders", "west", "brookend", morale: 100, goes: "coldwell"),
                ArmyScenario.Army("host", "east", "coldwell", morale: 80),
                ArmyScenario.Army("garrison", "east", "ashford", morale: 80),
            ],
            ArmyScenario.BattleSection(noise: 0, breakThreshold: 30, routThreshold: 10));

        run.SimulateTick();

        Assert.Equal([("host", 10.0), ("garrison", 20.0)], run.Armies.Where(a => a.Faction == "east").Select(a => (a.Id, a.Morale)));
        Assert.Empty(run.BrokenArmies);

        run.SimulateTicks(5);

        Assert.Equal([("host", "coldwell", Broken.Routed, 1)], run.BrokenArmies.Select(b => (b.Army, b.Place, b.How, b.Tick)));
        Assert.Equal((new AtPlace("ashford"), 20.0), run.Armies.Where(a => a.Id == "garrison").Select(a => (a.Position, a.Morale)).Single());
    }

    /// <summary>
    /// A run of an <see cref="ArmyScenario"/> with <paramref name="armies"/>, where the keeper, of the West, holds the seal
    /// at Dunmere. The armies of the East are bound to it and lose 60 morale, and an anchor destroys it on the first day.
    /// </summary>
    private static Run StartWithArmies(string[] armies, string? battles = null)
    {
        string json = LeaderScenario.JsonWithPeople(armies, [new LeaderScenario.Person("keeper", "west", "dunmere")], battles);
        json = ItemScenario.WithItems(
            json,
            """{ "id": "seal", "name": "the seal", "holder": "keeper", "effects": [ { "kind": "bound", "factions": ["east"], "moraleLoss": 60 } ] }""");
        json = TestScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    \"boundMoraleLost\": \"{date}: {army} quail at the end of {item}.\",");
        return Run.Start(
            LeaderScenario.Load(json, EffectScenario.Anchor("unmaking", """{ "kind": "destroyItem", "item": "seal", "holder": "keeper" }""")), seed: 1);
    }

    /// <summary>The map, held by the walker, to which <paramref name="characters"/> are bound.</summary>
    private static string BoundMap(params string[] characters) =>
        $$"""{ "id": "map", "name": "the map", "holder": "walker", "effects": [ { "kind": "bound", "characters": [ {{string.Join(", ", characters.Select(c => $"\"{c}\""))}} ] } ] }""";

    /// <summary>An <see cref="EffectScenario"/> with the template for a bound character's death.</summary>
    private static Scenario Load(string[] items, params string[] anchors) =>
        EffectScenario.Load(
            TestScenario.Replace(
                EffectScenario.Json(items), "\"templates\": {", "\"templates\": {\n    \"boundKilled\": \"{date}: {character} dies with {item}.\","),
            anchors);
}
