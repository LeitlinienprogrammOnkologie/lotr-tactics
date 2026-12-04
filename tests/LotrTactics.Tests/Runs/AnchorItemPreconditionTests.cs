using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// An anchor can ask about items (design §4, spec "Items"): whether one has been destroyed, and whether one is held by a
/// character or by someone on a side, each or its opposite. The scenarios are <see cref="EffectScenario"/>s: the walkers
/// (the walker and the friend, on the good side) wait at Ashford, the riders (evil) at Coldwell and the guard at Dunmere.
/// </summary>
public class AnchorItemPreconditionTests
{
    private const string Map = "map";

    private static readonly string Unmaking = Passing("unmaking", """{ "kind": "destroyItem", "item": "map" }""");

    [Fact]
    public void AnAnchorOnAnItemsDestructionRollsOnTheDayItIsDestroyedAndNotBefore()
    {
        var run = Play(Unmaking, Waiting("mourning", Destroyed(Map, destroyed: true)));

        Assert.Equal([("unmaking", 2), ("mourning", 2)], RolledOn(run));
    }

    [Fact]
    public void AnAnchorOnAnItemNotBeingDestroyedRollsOnlyWhileItIsWhole()
    {
        var run = Play(
            Unmaking,
            Waiting("vigil", Destroyed(Map, destroyed: false)),
            Waiting("late-vigil", Destroyed(Map, destroyed: false) + """, { "kind": "dateWindow", "from": "25 September 3018" }"""));

        Assert.Equal([("vigil", 0), ("unmaking", 2)], RolledOn(run));
    }

    [Fact]
    public void AnAnchorOnAnItemsHolderRollsOnceThatCharacterHoldsItAndItsOppositeOnceTheyDoNot()
    {
        var run = Play(
            Passing("gift", """{ "kind": "transferItem", "item": "map", "to": "friend" }"""),
            Waiting("friend-has-it", HeldBy(Map, "character", "friend", held: true)),
            Waiting("walker-has-it-not", HeldBy(Map, "character", "walker", held: false)));

        Assert.Equal([("gift", 2), ("friend-has-it", 2), ("walker-has-it-not", 2)], RolledOn(run));
    }

    [Theory]
    [InlineData("""{ "kind": "transferItem", "item": "map", "to": "rider", "byForce": true }""")]
    [InlineData("""{ "kind": "changeState", "character": "walker", "state": "corrupted", "side": "evil" }""")]
    public void AnAnchorOnAnItemHeldOnASideGoesByTheSideItsHolderIsOnNowAndItsOppositeLikewise(string effect)
    {
        // Either the map passes to the rider, who is evil, or the walker goes over to the evil side and keeps it. An anchor
        // on it being held on the evil side sees both, and so does one on it not being held on the good side.
        var run = Play(
            Passing("loss", effect),
            Waiting("evil-has-it", HeldBy(Map, "side", "evil", held: true)),
            Waiting("good-has-it-not", HeldBy(Map, "side", "good", held: false)),
            Waiting("good-has-it", HeldBy(Map, "side", "good", held: true)));

        Assert.Equal([("good-has-it", 0), ("loss", 2), ("evil-has-it", 2), ("good-has-it-not", 2)], RolledOn(run));
    }

    [Fact]
    public void ADestroyedItemIsHeldByNoOneAndOnNoSide()
    {
        // The walker held the map last. An anchor on it being held waits until the map is gone, and one on it not being held
        // rolls at once.
        const string afterwards = """, { "kind": "fired", "anchor": "unmaking" }""";
        var run = Play(
            Unmaking,
            Waiting("walker-has-it", HeldBy(Map, "character", "walker", held: true) + afterwards),
            Waiting("good-has-it", HeldBy(Map, "side", "good", held: true) + afterwards),
            Waiting("walker-has-it-not", HeldBy(Map, "character", "walker", held: false)),
            Waiting("good-has-it-not", HeldBy(Map, "side", "good", held: false)));

        Assert.Equal([("unmaking", 2), ("walker-has-it-not", 2), ("good-has-it-not", 2)], RolledOn(run));
    }

    [Theory]
    [InlineData("walker", true)]
    [InlineData("friend", false)]
    public void AnAnchorOnWhetherACharacterHoldsAnItemIsKnownToThatCharactersFaction(string character, bool held)
    {
        // As with an anchor on where characters are, the factions of the characters it names know it fired, and no others.
        var run = Play(Waiting("asked", HeldBy(Map, "character", character, held) + """, { "kind": "dateWindow", "from": "26 September 3018" }"""));

        Assert.Equal([EncounterScenario.Travellers], Assert.Single(run.Chronicle.Entries, e => e.Text == "26 September 3018: asked fires.").KnownTo);
    }

    private static string Destroyed(string item, bool destroyed) =>
        $$"""{ "kind": "itemDestruction", "item": "{{item}}", "destroyed": {{(destroyed ? "true" : "false")}} }""";

    /// <summary>A precondition on the item's holder, by <paramref name="by"/>, "character" or "side", with the id <paramref name="id"/>.</summary>
    private static string HeldBy(string item, string by, string id, bool held) =>
        $$"""{ "kind": "heldBy", "item": "{{item}}", "{{by}}": "{{id}}", "held": {{(held ? "true" : "false")}} }""";

    /// <summary>An anchor that always fires, on the third day, tick 2, and applies <paramref name="effects"/>.</summary>
    private static string Passing(string id, string effects) =>
        EffectScenario.Anchor(id, effects, """{ "kind": "dateWindow", "from": "25 September 3018" }""");

    /// <summary>An anchor with no effects that always fires, once <paramref name="preconditions"/> hold.</summary>
    private static string Waiting(string id, string preconditions) => EffectScenario.Anchor(id, effects: "", preconditions);

    /// <summary>The scenario with the map, held by the walker, and <paramref name="anchors"/>, played to its end.</summary>
    private static Run Play(params string[] anchors) =>
        Run.Complete(EffectScenario.Load(EffectScenario.Json(ItemScenario.Item(Map, holder: "walker")), anchors), seed: 1);

    /// <summary>Each anchor that rolled, with the tick it rolled on, in the order they did.</summary>
    private static List<(string Anchor, int Tick)> RolledOn(Run run) => [.. run.AnchorRolls.Select(r => (r.Anchor, r.Tick))];
}
