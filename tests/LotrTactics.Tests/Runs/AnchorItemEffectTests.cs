using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// An anchor can transfer or destroy an item (design §4). A holder who has claimed an item (design §5) refuses to hand
/// it over or destroy it, unless the anchor says it happens by force. The scenarios are <see cref="EffectScenario"/>s:
/// the walkers (the walker and the friend) wait at Ashford, the riders at Coldwell and the guard at Dunmere.
/// </summary>
public class AnchorItemEffectTests
{
    [Fact]
    public void AnAnchorCanHaveAnItemHandedToAnotherCharacterAndThoseWhoKnowOfItBelieveTheNewHolderHasIt()
    {
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(ItemScenario.Item("map", holder: "walker")),
                EffectScenario.Anchor("gift", """{ "kind": "transferItem", "item": "map", "from": "walker", "to": "friend" }""")),
            seed: 1);

        Assert.Equal("friend", run.HolderOf("map"));
        Assert.Equal([new ItemTransfer(0, "map", "walker", "friend")], run.ItemTransfers);
        Assert.Equal(
            ["23 September 3018: gift fires.", "23 September 3018: The friend takes the map from The walker."],
            run.Chronicle.Entries.Skip(1).Take(2).Select(e => e.Text));
        Assert.Equal([EncounterScenario.Travellers], run.Chronicle.Entries[2].KnownTo);
        Assert.Equal("friend", run.BeliefsOf(EncounterScenario.Travellers).WhoHolds("map")?.Holder);
        Assert.Null(run.BeliefsOf(EncounterScenario.Hunters).WhoHolds("map"));
    }

    [Fact]
    public void AHolderWhoHasClaimedAnItemRefusesToHandItOverSoTheTransferIsSkipped()
    {
        var run = FirstDay(ClaimedMap("""{ "kind": "transferItem", "item": "map", "to": "friend" }"""));

        Assert.Equal("walker", run.HolderOf("map"));
        Assert.Equal("map", Assert.Single(run.SkippedEffects).Subject);
        Assert.Contains("23 September 3018: part of the gift comes to nothing for the map.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void AnItemTakenByForceChangesHandsEvenIfItsHolderHasClaimedIt()
    {
        var run = FirstDay(ClaimedMap("""{ "kind": "transferItem", "item": "map", "to": "friend", "byForce": true }"""));

        Assert.Equal("friend", run.HolderOf("map"));
        Assert.Empty(run.SkippedEffects);
    }

    [Theory]
    [InlineData("""{ "kind": "transferItem", "item": "map", "from": "friend", "to": "champion" }""")]
    [InlineData("""{ "kind": "transferItem", "item": "map", "to": "rider" }""")]
    [InlineData("""{ "kind": "transferItem", "item": "map", "to": "walker" }""")]
    public void ATransferFromSomeoneWhoDoesNotHoldTheItemOrToSomeoneKilledOrWhoHoldsItAlreadyIsSkipped(string transfer)
    {
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(ItemScenario.Item("map", holder: "walker")),
                EffectScenario.Anchor("ambush", """{ "kind": "changeState", "character": "rider", "state": "killed", "byCompanyOf": "champion" }"""),
                EffectScenario.Anchor("gift", transfer)),
            seed: 1);

        Assert.Equal("walker", run.HolderOf("map"));
        Assert.Equal("gift", Assert.Single(run.SkippedEffects).Anchor);
    }

    [Fact]
    public void ADestroyedItemIsHeldByNoOneAndItsEffectsStop()
    {
        // The walker's will falls by 10 a day, until the item is destroyed on the third day, after that day's drain.
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(WillScenario.Item("ring", "walker", WillScenario.Drain(10))),
                EffectScenario.Anchor(
                    "unmaking",
                    """{ "kind": "destroyItem", "item": "ring", "holder": "walker" }""",
                    """{ "kind": "dateWindow", "from": "25 September 3018" }""")),
            seed: 1);

        Assert.True(run.IsDestroyed("ring"));
        Assert.Equal([new ItemDestruction(2, "ring", "walker")], run.ItemDestructions);
        Assert.Equal(70, run.PoolsOf("walker").Will);
    }

    [Fact]
    public void AnItemHeldOnASideThatIsDestroyedNoLongerEndsTheRunAsHeldByThatSide()
    {
        string json = EffectScenario.Json(ItemScenario.Item("map", holder: "rider"));
        json = ItemScenario.Replace(
            json,
            "\"endConditions\": [",
            "\"endConditions\": [ " + """{ "kind": "heldBy", "id": "lost", "item": "map", "side": "evil", "template": "{date}: {holder} has {item}." },""");

        var kept = Run.Complete(EffectScenario.Load(json), seed: 1);
        var destroyed = Run.Complete(EffectScenario.Load(json, EffectScenario.Anchor("unmaking", """{ "kind": "destroyItem", "item": "map" }""")), seed: 1);

        Assert.Equal("lost", kept.EndedBy);
        Assert.Equal("deadline", destroyed.EndedBy);
    }

    [Fact]
    public void ADestroyedItemLuresNoOne()
    {
        string json = WillScenario.WithPools(EffectScenario.Json(WillScenario.Item("trinket", "walker", LureScenario.Lure(strength: 10))), "friend", "\"will\": 10");
        json = ItemScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    " + LureScenario.Template);
        var run = Run.Start(EffectScenario.Load(json, EffectScenario.Anchor("unmaking", """{ "kind": "destroyItem", "item": "trinket" }""")), seed: 1);
        Assert.NotEmpty(run.LureGoalsOf("friend"));

        run.SimulateTick();

        Assert.Empty(run.LureGoalsOf("friend"));
    }

    [Fact]
    public void AHolderWhoHasClaimedAnItemWillNotDestroyItUnlessItIsDoneByForce()
    {
        var refused = FirstDay(ClaimedMap("""{ "kind": "destroyItem", "item": "map" }"""));
        var forced = FirstDay(ClaimedMap("""{ "kind": "destroyItem", "item": "map", "byForce": true }"""));

        Assert.False(refused.IsDestroyed("map"));
        Assert.Single(refused.SkippedEffects);
        Assert.True(forced.IsDestroyed("map"));
    }

    [Theory]
    [InlineData("""{ "kind": "destroyItem", "item": "map", "holder": "friend" }""")]
    [InlineData("""{ "kind": "destroyItem", "item": "map" }, { "kind": "destroyItem", "item": "map" }""")]
    [InlineData("""{ "kind": "destroyItem", "item": "map" }, { "kind": "transferItem", "item": "map", "to": "friend" }""")]
    public void AnItemNotHeldByTheNamedHolderOrAlreadyDestroyedIsLeftAsItIs(string effects)
    {
        var run = Run.Complete(
            EffectScenario.Load(EffectScenario.Json(ItemScenario.Item("map", holder: "walker")), EffectScenario.Anchor("gift", effects)),
            seed: 1);

        Assert.Equal("map", Assert.Single(run.SkippedEffects).Subject);
        Assert.Empty(run.ItemTransfers);
    }

    /// <summary>
    /// A scenario where the walker, whose will starts at 10, claims the map on the first day, and then the anchor "gift"
    /// fires with <paramref name="effect"/>. His will failing, he turns on the friend, so only the first day is played.
    /// </summary>
    private static Core.Scenarios.Scenario ClaimedMap(string effect) =>
        EffectScenario.Load(
            WillScenario.WithPools(EffectScenario.Json(WillScenario.Item("map", "walker", WillScenario.Claim(willAtMost: 50))), "walker", "\"will\": 10"),
            EffectScenario.Anchor("gift", effect));

    private static Run FirstDay(Core.Scenarios.Scenario scenario)
    {
        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();
        return run;
    }
}
