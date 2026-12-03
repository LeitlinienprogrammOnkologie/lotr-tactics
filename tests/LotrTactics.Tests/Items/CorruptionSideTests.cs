using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>
/// A corrupted character switches to the side named by what corrupted them (spec "Corruption to a named side"; design
/// §5), not to "the other side": the first item they hold that can corrupt, in the scenario's order of items, or with
/// none held, the last thing that lowered their will, or the anchor that corrupts them. In the scenarios with three
/// sides, the shadow is hostile to both good and evil, and no one starts on it.
/// </summary>
public class CorruptionSideTests
{
    private static readonly Side Shadow = new("shadow", "the shadow");

    [Fact]
    public void ANeutralCharacterWhoseWillADrainSpendsIsCorruptedToTheSideTheItemNames()
    {
        var run = Run.Start(
            Load(EncounterScenario.Json(travellersDisposition: 0, ridersAt: "coldwell"), WillScenario.ItemCorruptingTo("evil", "trinket", "walker", WillScenario.Drain(perDay: 4))),
            seed: 1);
        run.SimulateTick();

        Assert.Equal(Side.Neutral, run.SideOfFaction(EncounterScenario.Travellers));
        Assert.Equal((CharacterState.Corrupted, TestSides.Evil), (run.StateOf("walker"), run.SideOf("walker")));
    }

    [Fact]
    public void ACharacterWhoClaimsAnItemNamingTheirOwnSideIsCorruptedButStaysOnIt()
    {
        var run = Run.Start(
            Load(EncounterScenario.Json(ridersAt: "coldwell"), WillScenario.ItemCorruptingTo("good", "trinket", "walker", WillScenario.Claim(willAtMost: 10))),
            seed: 1);
        run.SimulateTick();

        Assert.Equal((CharacterState.Corrupted, TestSides.Good), (run.StateOf("walker"), run.SideOf("walker")));
        Assert.Equal(EncounterScenario.Travellers, run.Snapshot().Characters.Single(c => c.Id == "walker").Faction);
        Assert.Contains(run.Chronicle.Entries, e => e.Kind == "claim");
    }

    [Theory]
    [InlineData("shadow", "evil")]
    [InlineData("evil", "shadow")]
    public void ACharacterHoldingSeveralItemsOfOneCorruptionPowerIsCorruptedToTheSideOfTheFirstInScenarioOrder(string first, string second)
    {
        // The second item's drain alone spends the walker's will.
        var run = Run.Start(
            Load(
                ThreeSides(EncounterScenario.Json(ridersAt: "coldwell")),
                WillScenario.ItemCorruptingTo(first, "amulet", "walker", WillScenario.Drain(perDay: 1)),
                WillScenario.ItemCorruptingTo(second, "trinket", "walker", WillScenario.Drain(perDay: 4))),
            seed: 1);
        run.SimulateTick();

        Assert.Equal((CharacterState.Corrupted, first), (run.StateOf("walker"), run.SideOf("walker").Id));
    }

    [Theory]
    [InlineData("2", "1", "shadow")]
    [InlineData("1", "2.5", "evil")]
    public void TheItemWithTheGreatestCorruptionPowerNamesTheSideWhicheverSpentTheWill(string amulet, string trinket, string side)
    {
        // The trinket's drain alone spends the walker's will, and the amulet comes first in the scenario's order.
        Assert.Equal(side, SideAfterADay(amulet, trinket, WillScenario.Drain(perDay: 4)));
    }

    [Theory]
    [InlineData("2", "1", "shadow")]
    [InlineData("1", "2", "evil")]
    public void TheItemWithTheGreatestCorruptionPowerNamesTheSideEvenIfTheyClaimAnother(string amulet, string trinket, string side)
    {
        // The walker's will falls to 3, at which they claim the trinket, and no one claims the amulet.
        Assert.Equal(side, SideAfterADay(amulet, trinket, WillScenario.Claim(willAtMost: 3)));
    }

    /// <summary>
    /// The side the walker is corrupted to on the first day, holding an amulet that corrupts to the shadow and drains 1 a
    /// day, and a trinket that corrupts to evil, with <paramref name="trinketEffect"/>, each with its corruption power.
    /// </summary>
    private static string SideAfterADay(string amuletPower, string trinketPower, string trinketEffect)
    {
        var run = Run.Start(
            Load(
                ThreeSides(EncounterScenario.Json(ridersAt: "coldwell")),
                WillScenario.WithCorruptionPower(WillScenario.ItemCorruptingTo("shadow", "amulet", "walker", WillScenario.Drain(perDay: 1)), amuletPower),
                WillScenario.WithCorruptionPower(WillScenario.ItemCorruptingTo("evil", "trinket", "walker", trinketEffect), trinketPower)),
            seed: 1);
        run.SimulateTick();

        Assert.Equal(CharacterState.Corrupted, run.StateOf("walker"));
        return run.SideOf("walker").Id;
    }

    [Fact]
    public void AnAnchorCorruptsACharacterToTheSideItNames()
    {
        var run = Run.Start(
            EffectScenario.Load(
                ThreeSides(EffectScenario.Json()),
                EffectScenario.Anchor("whispers", """{ "kind": "changeState", "character": "friend", "state": "corrupted", "side": "shadow" }""")),
            seed: 1);
        run.SimulateTick();

        Assert.Equal((CharacterState.Corrupted, Shadow), (run.StateOf("friend"), run.SideOf("friend")));
        Assert.Null(run.Snapshot().Characters.Single(c => c.Id == "friend").Faction);
    }

    [Fact]
    public void AWillAnAnchorSpendsWithNoItemThatCanCorruptHeldFailsToTheSideTheAnchorNames()
    {
        var run = Run.Start(
            EffectScenario.Load(
                ThreeSides(WillScenario.WithPools(EffectScenario.Json(), "friend", "\"will\": 20")),
                EffectScenario.Anchor("blow", """{ "kind": "adjustPool", "character": "friend", "pool": "will", "by": -30, "corruptsTo": "shadow" }""")),
            seed: 1);
        run.SimulateTick();

        Assert.Equal((CharacterState.Corrupted, Shadow), (run.StateOf("friend"), run.SideOf("friend")));
    }

    [Fact]
    public void AWillAnAnchorSpendsFailsToTheSideOfAnItemThatCanCorruptHeldRatherThanTheAnchors()
    {
        var run = Run.Start(
            EffectScenario.Load(
                ThreeSides(WillScenario.WithPools(
                    EffectScenario.Json(WillScenario.ItemCorruptingTo("evil", "trinket", "friend", WillScenario.Drain(perDay: 0.5))), "friend", "\"will\": 20")),
                EffectScenario.Anchor("blow", """{ "kind": "adjustPool", "character": "friend", "pool": "will", "by": -30, "corruptsTo": "shadow" }""")),
            seed: 1);
        run.SimulateTick();

        Assert.Equal((CharacterState.Corrupted, TestSides.Evil), (run.StateOf("friend"), run.SideOf("friend")));
    }

    [Fact]
    public void AWillLoweredByAnItemAndSpentByAnAnchorAfterTheItemIsHandedOnFailsToTheAnchorsSide()
    {
        // The drain lowers the friend's will to 15 on the first evening and to 5 on the next, when the trinket then goes to
        // the walker and the blow spends the friend's will.
        var run = Run.Start(
            EffectScenario.Load(
                ThreeSides(WillScenario.WithPools(
                    EffectScenario.Json(WillScenario.ItemCorruptingTo("evil", "trinket", "friend", WillScenario.Drain(perDay: 10))), "friend", "\"will\": 25")),
                TestScenario.On(
                    "24 September 3018",
                    "blow",
                    """{ "kind": "transferItem", "item": "trinket", "to": "walker" }""",
                    """{ "kind": "adjustPool", "character": "friend", "pool": "will", "by": -30, "corruptsTo": "shadow" }""")),
            seed: 1);
        run.SimulateTicks(2);

        Assert.Equal((CharacterState.Corrupted, Shadow), (run.StateOf("friend"), run.SideOf("friend")));
    }

    /// <summary>Loads <paramref name="json"/> holding <paramref name="items"/>, in which the walker's will starts at 4.</summary>
    private static Scenario Load(string json, params string[] items) =>
        EncounterScenario.Load(WillScenario.WithPools(WillScenario.WithItems(json, items), "walker", "\"will\": 4"));

    /// <summary>
    /// <paramref name="json"/> with a third side, the shadow, hostile to good and evil. Each faction's disposition of one
    /// number, which only two sides allow, becomes the same dispositions toward good and evil, and 0 toward the shadow.
    /// </summary>
    private static string ThreeSides(string json) =>
        TestSides.WithDispositionsTowardEach(
            TestScenario.Replace(
                TestScenario.Replace(json, """{ "id": "evil", "name": "evil" }""", """{ "id": "evil", "name": "evil" }, { "id": "shadow", "name": "the shadow" }"""),
                """ ["good", "evil"] ],""",
                """ ["good", "evil"], ["shadow", "good"], ["shadow", "evil"] ],"""));
}
