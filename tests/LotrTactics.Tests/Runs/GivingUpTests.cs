using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// An active character whose hope is spent gives up (design §5), at the point of the day where a spent will fails. The
/// scenarios are <see cref="EffectScenario"/>s: the walkers (the walker and the friend) wait at Ashford, the riders at
/// Coldwell and the guard at Dunmere.
/// </summary>
public class GivingUpTests
{
    [Fact]
    public void ACharacterWhoseHopeAnAnchorSpendsGivesUpThatDayWhereTheyStand()
    {
        var run = Run.Start(
            EffectScenario.Load(
                WillScenario.WithPools(EffectScenario.Json(), "friend", "\"hope\": 20"),
                EffectScenario.Anchor("news", """{ "kind": "adjustPool", "character": "friend", "pool": "hope", "by": -20 }""")),
            seed: 1);
        run.SimulateTick();

        Assert.Equal([new StateChange(0, "friend", CharacterState.Active, CharacterState.GaveUp)], run.StateChanges);
        Assert.Equal(["walker", "friend"], run.Companies.Single(c => c.Id == "walkers").Members);
        Assert.Equal(
            ["23 September 3018: news fires. [travellers]", "23 September 3018: The friend gives up. [travellers]"],
            run.Chronicle.Entries.Skip(1).Select(EncounterTests.Known));
    }

    [Fact]
    public void AHopeThatIsSpentAsTheDayEndsRunsOutWhereAWillDoesBeforeTheAnchorsRoll()
    {
        var run = Run.Start(
            EffectScenario.Load(
                WillScenario.WithPools(WillScenario.WithPools(EffectScenario.Json(Trinket), "friend", "\"hope\": 0"), "walker", "\"will\": 4"),
                EffectScenario.Anchor("omen", effects: "")),
            seed: 1);
        run.SimulateTick();

        Assert.Equal(
            [
                "23 September 3018: the will of The walker fails.",
                "23 September 3018: The friend gives up.",
                "23 September 3018: omen fires.",
            ],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
    }

    [Fact]
    public void WillsFailAndCharactersGiveUpInTheScenariosOrderOfCharacters()
    {
        // The walker comes before the friend, whichever of them the anchor names first and whichever pool each has spent.
        var run = Run.Start(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor(
                    "blow",
                    """
                    { "kind": "adjustPool", "character": "friend", "pool": "will", "by": -100, "corruptsTo": "evil" },
                    { "kind": "adjustPool", "character": "walker", "pool": "hope", "by": -100 }
                    """)),
            seed: 1);
        run.SimulateTick();

        Assert.Equal(
            [
                new StateChange(0, "walker", CharacterState.Active, CharacterState.GaveUp),
                new StateChange(0, "friend", CharacterState.Active, CharacterState.Corrupted),
            ],
            run.StateChanges);
    }

    [Fact]
    public void ACharacterWhoseWillAndHopeAreBothSpentIsCorruptedAndDoesNotGiveUp()
    {
        var run = Run.Start(
            EffectScenario.Load(WillScenario.WithPools(EffectScenario.Json(Trinket), "walker", "\"will\": 4, \"hope\": 0")), seed: 1);
        run.SimulateTicks(5);

        Assert.Equal([new StateChange(0, "walker", CharacterState.Active, CharacterState.Corrupted)], run.StateChanges);
    }

    [Fact]
    public void ACharacterWhoseWillFailedDoesNotGiveUpTheSameDayEvenIfAnAnchorRedeemsThem()
    {
        // The walker's will fails as the day ends, and that day an anchor redeems him, with his hope still spent.
        var run = Run.Start(
            EffectScenario.Load(
                WillScenario.WithPools(EffectScenario.Json(Trinket), "walker", "\"will\": 4, \"hope\": 0"),
                EffectScenario.Anchor("mercy", $$"""{{Restore}}, { "kind": "adjustPool", "character": "walker", "pool": "will", "by": 50 }""")),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(CharacterState.Active, run.StateOf("walker"));
        run.SimulateTick();

        Assert.Equal(new StateChange(1, "walker", CharacterState.Active, CharacterState.GaveUp), run.StateChanges[^1]);
        Assert.Equal(3, run.StateChanges.Count);
    }

    [Fact]
    public void ACharacterWhoGaveUpIsNotCorruptedTheSameDayEvenIfAnAnchorRestoresThem()
    {
        // The walker gives up as the day ends, and that day one anchor restores him and the next spends his will. He holds
        // an item he would claim with a spent will, and claims it only as his will fails.
        var run = Run.Start(
            EffectScenario.Load(
                WillScenario.WithPools(EffectScenario.Json(WillScenario.Item("map", holder: "walker", WillScenario.Claim())), "walker", "\"hope\": 0"),
                EffectScenario.Anchor("comfort", $"{Restore}, {RaiseHope}"),
                EffectScenario.Anchor("blow", """{ "kind": "adjustPool", "character": "walker", "pool": "will", "by": -100, "corruptsTo": "evil" }""")),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(CharacterState.Active, run.StateOf("walker"));
        Assert.Empty(run.Claims);
        run.SimulateTick();

        Assert.Equal(new StateChange(1, "walker", CharacterState.Active, CharacterState.Corrupted), run.StateChanges[^1]);
        Assert.Equal(3, run.StateChanges.Count);
        Assert.Equal([new ItemClaim(1, "map", "walker")], run.Claims);
    }

    [Theory]
    [InlineData(Restore, RaiseHope)]
    [InlineData(RaiseHope, Restore)]
    public void AnAnchorThatRestoresThemAndRaisesTheirHopeUndoesItWhicheverEffectComesFirst(string first, string second)
    {
        var run = Run.Complete(WithAnAnchorOnTheThirdDay($"{first}, {second}"), seed: 1);

        Assert.Equal(
            [
                new StateChange(0, "walker", CharacterState.Active, CharacterState.GaveUp),
                new StateChange(2, "walker", CharacterState.GaveUp, CharacterState.Active),
            ],
            run.StateChanges);
        Assert.Equal((CharacterState.Active, 50), (run.StateOf("walker"), run.PoolsOf("walker").Hope));
        Assert.Contains("25 September 3018: The walker is restored.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void RestoredWithTheirHopeStillSpentTheyGiveUpAgainAtOnce()
    {
        var run = Run.Complete(WithAnAnchorOnTheThirdDay(Restore), seed: 1);

        Assert.Equal(
            [
                "25 September 3018: comfort fires.",
                "25 September 3018: The walker is restored.",
                "25 September 3018: The walker gives up.",
            ],
            run.Chronicle.Entries.Where(e => e.Tick == 2).Select(e => e.Text));
        Assert.Equal(CharacterState.GaveUp, run.StateOf("walker"));
    }

    [Fact]
    public void HopeRisingAloneDoesNotRestoreThem()
    {
        var run = Run.Complete(WithAnAnchorOnTheThirdDay(RaiseHope), seed: 1);

        Assert.Equal((CharacterState.GaveUp, 50), (run.StateOf("walker"), run.PoolsOf("walker").Hope));
        Assert.Single(run.StateChanges);
    }

    [Fact]
    public void ASubduedCharacterWhoseHopeIsSpentGivesUpOnceTheyAreFree()
    {
        var run = Run.Start(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor(
                    "capture",
                    """
                    { "kind": "changeState", "character": "walker", "state": "subdued", "byCompanyOf": "rider" },
                    { "kind": "adjustPool", "character": "walker", "pool": "hope", "by": -100 }
                    """),
                EffectScenario.Anchor("rescue", Restore, """{ "kind": "dateWindow", "from": "24 September 3018" }""")),
            seed: 1);

        run.SimulateTick();
        Assert.Equal((CharacterState.Subdued, 0), (run.StateOf("walker"), run.PoolsOf("walker").Hope));
        run.SimulateTick();

        Assert.Equal(new StateChange(1, "walker", CharacterState.Active, CharacterState.GaveUp), run.StateChanges[^1]);
    }

    /// <summary>The walker's hope starts spent, and an anchor with <paramref name="effects"/> fires on 25 September.</summary>
    private static Scenario WithAnAnchorOnTheThirdDay(string effects) =>
        EffectScenario.Load(
            WillScenario.WithPools(EffectScenario.Json(), "walker", "\"hope\": 0"),
            EffectScenario.Anchor("comfort", effects, """{ "kind": "dateWindow", "from": "25 September 3018" }"""));

    private const string Restore ="""{ "kind": "changeState", "character": "walker", "state": "active" }""";

    private const string RaiseHope = """{ "kind": "adjustPool", "character": "walker", "pool": "hope", "by": 50 }""";

    /// <summary>The walker's trinket, which drains a will of 4 by 4 a day, so that it is spent at the end of the first day.</summary>
    private static readonly string Trinket = WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 4));
}
