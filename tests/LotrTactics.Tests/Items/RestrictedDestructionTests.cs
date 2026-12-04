using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.Items;

/// <summary>
/// An item with restricted destruction can be destroyed at one place only (design §5, spec "Items"): an anchor's effect that
/// destroys it anywhere else is skipped, and the chronicle notes it. The item is where its holder is. The scenarios are
/// <see cref="EffectScenario"/>s: the walker, who holds the map, waits at Ashford with the friend, the rider is at Coldwell
/// and the champion at Dunmere.
/// </summary>
public class RestrictedDestructionTests
{
    private const string Destroy = """{ "kind": "destroyItem", "item": "map" }""";

    [Fact]
    public void AnItemIsDestroyedAtThePlaceItNames()
    {
        var run = Play(destroyedAt: "ashford", Destroy);

        Assert.Equal([new ItemDestruction(0, "map", "walker")], run.ItemDestructions);
        Assert.Empty(run.SkippedEffects);
    }

    [Fact]
    public void AnywhereElseTheEffectIsSkippedAndNotedAndTheAnchorsOtherEffectsStillApply()
    {
        var run = Play(destroyedAt: "dunmere", Destroy + """, { "kind": "transferItem", "item": "map", "to": "friend" }""");

        Assert.False(run.IsDestroyed("map"));
        Assert.Equal("map", Assert.Single(run.SkippedEffects).Subject);
        Assert.Contains("23 September 3018: part of the unmaking comes to nothing for the map.", run.Chronicle.Entries.Select(e => e.Text));
        Assert.Equal("friend", run.HolderOf("map"));
    }

    [Fact]
    public void ForceDoesNotLetAnItemBeDestroyedElsewhere()
    {
        var run = Play(destroyedAt: "dunmere", """{ "kind": "destroyItem", "item": "map", "byForce": true }""");

        Assert.False(run.IsDestroyed("map"));
        Assert.Equal("map", Assert.Single(run.SkippedEffects).Subject);
    }

    [Theory]
    [InlineData("""{ "kind": "moveCharacter", "character": "walker", "place": "dunmere" }""", "walker")]
    [InlineData("""{ "kind": "transferItem", "item": "map", "to": "champion" }""", "champion")]
    [InlineData("""{ "kind": "changeState", "character": "walker", "state": "subdued", "byCompanyOf": "champion" }""", "walker")]
    public void AnEarlierEffectCanBringTheItemThereWithItsHolderWhateverStateTheyAreIn(string bringsIt, string holder)
    {
        // The map can be destroyed only at Dunmere, and the walker is at Ashford. He goes there, or it passes to the
        // champion who is there, or the champion's company holds him captive there.
        var run = Play(destroyedAt: "dunmere", bringsIt + ", " + Destroy);

        Assert.Equal([new ItemDestruction(0, "map", holder)], run.ItemDestructions);
        Assert.Empty(run.SkippedEffects);
    }

    [Theory]
    [InlineData("ashford")]
    [InlineData("dunmere")]
    public void OnARouteAnItemIsAtNeitherEndOfIt(string destroyedAt)
    {
        // Dunmere is three days from Ashford. The walkers set out on the second day, and that evening they are on the way.
        const string goals = """ "goals": [ { "kind": "reachPlace", "place": "dunmere", "weight": 1 } ] }""";
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(RestrictedMap(destroyedAt)),
                EffectScenario.Anchor(
                    "errand", $$"""{ "kind": "rewriteGoals", "character": "walker", {{goals}}, { "kind": "rewriteGoals", "character": "friend", {{goals}}"""),
                EffectScenario.Anchor("unmaking", Destroy, """{ "kind": "dateWindow", "from": "24 September 3018" }""")),
            seed: 1);

        Assert.Contains("24 September 3018: The walkers set out from Ashford for Dunmere.", run.Chronicle.Entries.Select(e => e.Text));
        Assert.False(run.IsDestroyed("map"));
        Assert.Equal((1, "unmaking", "map"), run.SkippedEffects.Select(s => (s.Tick, s.Anchor, s.Subject)).Single());
    }

    [Fact]
    public void AKilledHolderIsNowhereSoWhatTheyKeptCannotBeDestroyed()
    {
        // The walker, who has left the friend, dies at Ashford by the hand of his own side, so no one takes the map.
        var run = Play(
            destroyedAt: "ashford",
            """
            { "kind": "leaveCompany", "character": "walker" },
            { "kind": "changeState", "character": "walker", "state": "killed", "byCompanyOf": "champion" },
            """ + Destroy);

        Assert.Equal("walker", run.HolderOf("map"));
        Assert.False(run.IsDestroyed("map"));
        Assert.Equal("map", Assert.Single(run.SkippedEffects).Subject);
    }

    [Theory]
    [InlineData("\"place\": \"ashford\"", "\"place\": \"eastmoor\"", "items[0].effects[0].place names 'eastmoor', which is not a place on the map")]
    [InlineData(", \"place\": \"ashford\"", "", "missing required properties including: 'place'")]
    [InlineData("\"place\": \"ashford\"", "\"place\": 3", "$.items[0].effects[0].place")]
    [InlineData(
        "\"place\": \"ashford\" }",
        """ "place": "ashford" }, { "kind": "drain", "perDay": 1 }, { "kind": "restrictedDestruction", "place": "dunmere" }""",
        "items[0].effects[2] is a second restrictedDestruction, but an item can be destroyed at only one place.")]
    public void ABadRestrictedDestructionFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        string json = EffectScenario.Json(ItemScenario.Replace(RestrictedMap("ashford"), valid, invalid));

        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(json));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOnePlaceLoadsFromTheItemsEffects()
    {
        var scenario = EffectScenario.Load(EffectScenario.Json(RestrictedMap("ashford")));

        Assert.Equal([new RestrictedDestruction("ashford")], scenario.Item("map").Effects);
    }

    private static Run Play(string destroyedAt, string effects) =>
        Run.Complete(EffectScenario.Load(EffectScenario.Json(RestrictedMap(destroyedAt)), EffectScenario.Anchor("unmaking", effects)), seed: 1);

    /// <summary>The map, which the walker holds and which can be destroyed only at <paramref name="place"/>.</summary>
    private static string RestrictedMap(string place) =>
        $$"""{ "id": "map", "name": "the map", "holder": "walker", "effects": [ { "kind": "restrictedDestruction", "place": "{{place}}" } ] }""";
}
