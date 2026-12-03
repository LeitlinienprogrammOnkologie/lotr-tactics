using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>
/// Whatever can corrupt a character names the side they switch to (spec "Corruption to a named side"): an item that can
/// corrupt, in <c>items[].corruptsTo</c>; an anchor's change of state to corrupted, in its <c>side</c>; and an anchor's
/// effect that lowers a will, in its <c>corruptsTo</c>. A character could otherwise be corrupted with nothing naming a
/// side, so leaving one out is a load error naming the field.
/// </summary>
public class CorruptionSideFileTests
{
    [Fact]
    public void AnItemAndTheAnchorEffectsThatCanCorruptNameTheirSides()
    {
        var scenario = EffectScenario.Load(
            EffectScenario.Json(WillScenario.ItemCorruptingTo("good", "trinket", "walker", WillScenario.Drain(perDay: 1)), Item("pebble", "")),
            EffectScenario.Anchor(
                "fall",
                """{ "kind": "changeState", "character": "friend", "state": "corrupted", "side": "evil" }, { "kind": "adjustPool", "character": "walker", "pool": "will", "by": -5, "corruptsTo": "good" }"""));

        Assert.Equal([TestSides.Good, null], scenario.Items.Select(i => i.CorruptsTo));
        Assert.Equal(
            [new ChangeState("friend", CharacterState.Corrupted, Side: TestSides.Evil), new AdjustPool("walker", Pool.Will, -5, TestSides.Good)],
            scenario.Anchors.Single().Effects);
    }

    [Theory]
    [InlineData("""{ "kind": "drain", "perDay": 1 }""")]
    [InlineData("""{ "kind": "claim", "willAtMost": 0 }""")]
    [InlineData("""{ "kind": "worn", "stealthBonus": 5, "extraDrain": 1, "signalTo": "hunters" }""")]
    public void AnItemThatCanCorruptNeedsTheSideItCorruptsTo(string effect)
    {
        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(EffectScenario.Json(Item("trinket", effect))));

        Assert.Contains("items[0].corruptsTo is needed", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnItemThatCanCorruptHasACorruptionPowerOf1UnlessItGivesItsOwn()
    {
        string trinket = WillScenario.ItemCorruptingTo("evil", "trinket", "walker", WillScenario.Drain(perDay: 1));
        string amulet = WillScenario.WithCorruptionPower(WillScenario.ItemCorruptingTo("evil", "amulet", "walker", WillScenario.Drain(perDay: 1)), "2.5");

        Assert.Equal([1, 2.5], EffectScenario.Load(EffectScenario.Json(trinket, amulet)).Items.Select(i => i.CorruptionPower));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void ACorruptionPowerIsMoreThan0(string power)
    {
        string trinket = WillScenario.WithCorruptionPower(WillScenario.ItemCorruptingTo("evil", "trinket", "walker", WillScenario.Drain(perDay: 1)), power);

        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(EffectScenario.Json(trinket)));

        Assert.Contains($"items[0].corruptionPower must be more than 0, but is {power}.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACorruptionPowerIsOnlyForAnItemThatCanCorrupt()
    {
        string pebble = WillScenario.WithCorruptionPower(WillScenario.ItemCorruptingTo("evil", "pebble", "walker"), "2");

        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(EffectScenario.Json(pebble)));

        Assert.Contains("items[0].corruptionPower is only for an item that can corrupt", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnItemThatCannotCorruptNeedsNoSide()
    {
        var scenario = EffectScenario.Load(ItemScenario.Replace(
            EffectScenario.Json(Item("cloak", """{ "kind": "worn", "stealthBonus": 5, "extraDrain": 0, "signalTo": "hunters" }""")),
            "\"templates\": {",
            "\"templates\": { " + WornScenario.Template));

        Assert.Null(scenario.Items.Single().CorruptsTo);
    }

    [Theory]
    [InlineData("east")]
    [InlineData("neutral")]
    public void AnItemCorruptsOnlyToOneOfTheScenariosSides(string side)
    {
        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(EffectScenario.Json(
            WillScenario.ItemCorruptingTo(side, "trinket", "walker", WillScenario.Drain(perDay: 1)))));

        Assert.Contains($"items[0].corruptsTo names '{side}', which is not one of the scenario's sides ('good', 'evil')", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "kind": "changeState", "character": "friend", "state": "corrupted" }""", "anchors[0].effects[0].side is needed")]
    [InlineData("""{ "kind": "changeState", "character": "friend", "state": "corrupted", "side": "east" }""", "anchors[0].effects[0].side names 'east'")]
    [InlineData("""{ "kind": "changeState", "character": "friend", "state": "gaveUp", "side": "evil" }""", "anchors[0].effects[0].side is only for a change to \"corrupted\"")]
    [InlineData("""{ "kind": "adjustPool", "character": "friend", "pool": "will", "by": -5 }""", "anchors[0].effects[0].corruptsTo is needed, because the effect lowers a will")]
    [InlineData("""{ "kind": "adjustPool", "character": "friend", "pool": "will", "by": -5, "corruptsTo": "neutral" }""", "anchors[0].effects[0].corruptsTo names 'neutral'")]
    [InlineData("""{ "kind": "adjustPool", "character": "friend", "pool": "will", "by": 5, "corruptsTo": "evil" }""", "anchors[0].effects[0].corruptsTo is only for an effect that lowers a will")]
    [InlineData("""{ "kind": "adjustPool", "character": "friend", "pool": "hope", "by": -5, "corruptsTo": "evil" }""", "anchors[0].effects[0].corruptsTo is only for an effect that lowers a will")]
    public void AnAnchorEffectThatCanCorruptNamesTheSideAndNoOtherEffectDoes(string effect, string expected)
    {
        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(EffectScenario.Json(), EffectScenario.Anchor("fall", effect)));

        Assert.Contains(expected, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACharacterWhoseWillStartsSpentHoldsAnItemThatCanCorrupt()
    {
        string spent = WillScenario.WithPools(EffectScenario.Json(), "walker", "\"will\": 0");
        string holding = WillScenario.WithPools(
            EffectScenario.Json(WillScenario.ItemCorruptingTo("evil", "trinket", "walker", WillScenario.Claim())), "walker", "\"will\": 0");

        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(spent));

        Assert.Contains("characters[0].pools.will starts at 0", e.Message, StringComparison.Ordinal);
        Assert.Contains("holds no item that can corrupt", e.Message, StringComparison.Ordinal);
        Assert.Equal(TestSides.Evil, EffectScenario.Load(holding).Items.Single().CorruptsTo);
    }

    /// <summary>An item the walker holds, with the effect <paramref name="effect"/> (none if empty) and no side named.</summary>
    private static string Item(string id, string effect) =>
        $$"""{ "id": "{{id}}", "name": "the {{id}}", "holder": "walker", "effects": [ {{effect}} ] }""";
}
