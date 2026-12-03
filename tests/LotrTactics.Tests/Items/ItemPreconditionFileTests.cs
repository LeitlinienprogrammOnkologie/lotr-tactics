using LotrTactics.Core.Anchors;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>
/// What an anchor asks about items (design §4, spec "Items") is scenario data: whether one has been destroyed, and whether
/// one is held by a character or on a side, load from the anchor's preconditions, and wrong ones are rejected, naming the
/// field. The scenarios are <see cref="EffectScenario"/>s.
/// </summary>
public class ItemPreconditionFileTests
{
    private const string Destruction = """{ "kind": "itemDestruction", "item": "map", "destroyed": true }""";

    private const string HeldByTheWalker = """{ "kind": "heldBy", "item": "map", "character": "walker", "held": false }""";

    private const string HeldOnTheEvilSide = """{ "kind": "heldBy", "item": "map", "side": "evil", "held": true }""";

    private const string HeldByNeutrals = """{ "kind": "heldBy", "item": "map", "side": "neutral", "held": false }""";

    [Fact]
    public void PreconditionsOnItemsLoad()
    {
        var preconditions = Load(string.Join(", ", Destruction, HeldByTheWalker, HeldOnTheEvilSide, HeldByNeutrals)).Anchors[0].Preconditions;

        Assert.Equal(
            [
                new ItemDestroyed("map", Destroyed: true),
                new ItemHeldBy("map", "walker", Held: false),
                new ItemHeldOnSide("map", TestSides.Evil, Held: true),
                new ItemHeldOnSide("map", Side.Neutral, Held: false),
            ],
            preconditions);
    }

    [Theory]
    [InlineData(Destruction, "\"map\"", "\"compass\"", "anchors[0].preconditions[0].item names 'compass', which is not one of the scenario's items.")]
    [InlineData(Destruction, "\"item\": \"map\", ", "", "missing required properties including: 'item'")]
    [InlineData(Destruction, ", \"destroyed\": true", "", "anchors[0].preconditions[0].destroyed is needed: true for destroyed, or false for not destroyed.")]
    [InlineData(Destruction, "true", "\"yes\"", "$.anchors[0].preconditions[0].destroyed")]
    [InlineData(HeldByTheWalker, "\"map\"", "\"compass\"", "anchors[0].preconditions[0].item names 'compass', which is not one of the scenario's items.")]
    [InlineData(HeldByTheWalker, "\"item\": \"map\", ", "", "missing required properties including: 'item'")]
    [InlineData(HeldByTheWalker, "\"walker\"", "\"stranger\"", "anchors[0].preconditions[0].character names 'stranger', who is not one of the scenario's characters.")]
    [InlineData(HeldByTheWalker, ", \"held\": false", "", "anchors[0].preconditions[0].held is needed: true for held, or false for not held.")]
    [InlineData(HeldByTheWalker, "false", "0", "$.anchors[0].preconditions[0].held")]
    [InlineData(HeldByTheWalker, "\"character\": \"walker\", ", "", "anchors[0].preconditions[0] must name a character or a side.")]
    [InlineData(HeldByTheWalker, "\"held\"", "\"side\": \"good\", \"held\"", "anchors[0].preconditions[0] names both a character and a side, but must name only one.")]
    [InlineData(HeldOnTheEvilSide, "\"evil\"", "\"wicked\"", "anchors[0].preconditions[0].side names 'wicked', which is not one of the scenario's sides ('good', 'evil') or \"neutral\".")]
    public void ABadPreconditionOnAnItemFailsToLoadNamingTheField(string precondition, string valid, string invalid, string reason)
    {
        Assert.Contains(valid, precondition, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(precondition.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    private static Scenario Load(string preconditions) =>
        EffectScenario.Load(EffectScenario.Json(ItemScenario.Item("map", holder: "walker")), EffectScenario.Anchor("omen", effects: "", preconditions));
}
