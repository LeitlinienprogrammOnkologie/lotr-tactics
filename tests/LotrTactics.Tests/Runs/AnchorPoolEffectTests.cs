using LotrTactics.Core.Characters;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// An anchor can adjust a character's pool (design §4), and what a spent will brings about (design §5) follows at once,
/// on the day the anchor fires. The scenarios are <see cref="EffectScenario"/>s: the walkers (the walker and the friend)
/// wait at Ashford, the riders at Coldwell and the guard at Dunmere.
/// </summary>
public class AnchorPoolEffectTests
{
    [Fact]
    public void AnAnchorCanRaiseOrLowerAPoolWhichStaysFrom0To100()
    {
        var run = Run.Complete(
            EffectScenario.Load(
                WillScenario.WithPools(EffectScenario.Json(), "friend", "\"will\": 95, \"hope\": 60"),
                EffectScenario.Anchor(
                    "omen",
                    """
                    { "kind": "adjustPool", "character": "friend", "pool": "hope", "by": -25 },
                    { "kind": "adjustPool", "character": "friend", "pool": "will", "by": 10 }
                    """)),
            seed: 1);

        Assert.Equal(new Pools(Will: 100, Hope: 35), run.PoolsOf("friend"));
    }

    [Fact]
    public void AWillAnAnchorSpendsFailsOnTheDayItFires()
    {
        // Turned, the friend would fall upon the walker the next day, so only the first day is played.
        var run = Run.Start(
            EffectScenario.Load(
                WillScenario.WithPools(EffectScenario.Json(), "friend", "\"will\": 20"),
                EffectScenario.Anchor("blow", """{ "kind": "adjustPool", "character": "friend", "pool": "will", "by": -20, "corruptsTo": "evil" }""")),
            seed: 1);
        run.SimulateTick();

        Assert.Equal([new StateChange(0, "friend", CharacterState.Active, CharacterState.Corrupted)], run.StateChanges);
        Assert.Equal(
            ["23 September 3018: blow fires.", "23 September 3018: the will of The friend fails."],
            run.Chronicle.Entries.Skip(1).Take(2).Select(e => e.Text));
        Assert.Equal([EncounterScenario.Travellers], run.Chronicle.Entries[2].KnownTo);
    }

    [Fact]
    public void AnItemAnAnchorHandsToACharacterOfLowWillIsClaimedOnTheSameDay()
    {
        var scenario = EffectScenario.Load(
            WillScenario.WithPools(EffectScenario.Json(WillScenario.Item("map", "walker", WillScenario.Claim(willAtMost: 50))), "friend", "\"will\": 30"),
            EffectScenario.Anchor("gift", """{ "kind": "transferItem", "item": "map", "to": "friend" }"""));
        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();

        Assert.Equal(CharacterState.Corrupted, run.StateOf("friend"));
        Assert.Equal(
            [
                "23 September 3018: gift fires.",
                "23 September 3018: The friend takes the map from The walker.",
                "23 September 3018: the will of The friend fails.",
                "23 September 3018: The friend claims the map and will not give it up.",
            ],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
    }

    [Fact]
    public void ThePoolOfACharacterWhoIsKilledIsLeftAsItIs()
    {
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor(
                    "ambush",
                    """
                    { "kind": "changeState", "character": "walker", "state": "killed", "byCompanyOf": "rider" },
                    { "kind": "adjustPool", "character": "walker", "pool": "hope", "by": -50 }
                    """)),
            seed: 1);

        Assert.Equal(Pools.Full, run.PoolsOf("walker"));
        Assert.Equal("walker", Assert.Single(run.SkippedEffects).Subject);
    }
}
