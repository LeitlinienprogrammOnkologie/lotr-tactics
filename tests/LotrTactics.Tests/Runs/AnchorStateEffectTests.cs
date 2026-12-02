using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// An anchor can change a character's state (design §4), through the same rules as any other change of state (design
/// §5): it can kill, subdue, corrupt, make a character give up, or bring them back. The scenarios are
/// <see cref="EffectScenario"/>s: the walkers wait at Ashford, the riders at Coldwell and the guard at Dunmere.
/// </summary>
public class AnchorStateEffectTests
{
    [Fact]
    public void AnAnchorCanKillACharacterAtTheHandsOfAnotherCompany()
    {
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor("ambush", """{ "kind": "changeState", "character": "walker", "state": "killed", "byCompanyOf": "rider" }""")),
            seed: 1);

        Assert.Equal(CharacterState.Killed, run.StateOf("walker"));
        Assert.Equal([new StateChange(0, "walker", CharacterState.Active, CharacterState.Killed, By: "riders", Permanent: true)], run.StateChanges);
        Assert.Equal(["friend"], run.Companies.Single(c => c.Id == "walkers").Members);
        Assert.DoesNotContain(run.Companies, c => c.Members.Contains("walker"));
        Assert.Equal(
            ["23 September 3018: ambush fires.", "23 September 3018: The walker is killed by The riders."],
            run.Chronicle.Entries.Skip(1).Take(2).Select(e => e.Text));
    }

    [Fact]
    public void AnEffectThatCanNoLongerApplyIsSkippedAndNotedWhileTheOthersStillApply()
    {
        // On the same day, a later anchor would take the walker the first one killed, and move him and the friend.
        var scenario = EffectScenario.Load(
            EffectScenario.Json(),
            EffectScenario.Anchor("ambush", KillWalker),
            EffectScenario.Anchor(
                "pursuit",
                """
                { "kind": "changeState", "character": "walker", "state": "subdued", "byCompanyOf": "rider" },
                { "kind": "moveCharacter", "character": "walker", "place": "brookend" },
                { "kind": "moveCharacter", "character": "friend", "place": "brookend" }
                """));

        var run = Run.Complete(scenario, seed: 1);

        var pursuit = scenario.Anchors[1];
        Assert.Equal(
            [new SkippedEffect(0, "pursuit", pursuit.Effects[0], "walker"), new SkippedEffect(0, "pursuit", pursuit.Effects[1], "walker")],
            run.SkippedEffects);
        Assert.Equal(
            [
                "23 September 3018: pursuit fires.",
                "23 September 3018: part of the pursuit comes to nothing for The walker.",
                "23 September 3018: part of the pursuit comes to nothing for The walker.",
            ],
            run.Chronicle.Entries.Skip(3).Take(3).Select(e => e.Text));
        Assert.Equal(CharacterState.Killed, run.StateOf("walker"));
        Assert.Equal(new AtPlace("brookend"), run.Companies.Single(c => c.Members.Contains("friend")).Position);
    }

    [Fact]
    public void ACharacterSubduedByAnAnchorIsHeldByTheNamedCompanyWhichTakesWhatTheyCarry()
    {
        var run = Run.Start(
            EffectScenario.Load(
                EffectScenario.Json(ItemScenario.Item("map", holder: "walker")),
                EffectScenario.Anchor("capture", """{ "kind": "changeState", "character": "walker", "state": "subdued", "byCompanyOf": "rider" }""")),
            seed: 1);
        run.SimulateTick();

        Assert.Equal(CharacterState.Subdued, run.StateOf("walker"));
        Assert.Equal(["rider", "walker"], run.Companies.Single(c => c.Id == "riders").Members);
        Assert.Equal("rider", run.HolderOf("map"));
        Assert.Equal(
            [
                "23 September 3018: capture fires.",
                "23 September 3018: The walker is taken by The riders.",
                "23 September 3018: The rider takes the map from The walker.",
            ],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
    }

    [Fact]
    public void ACharacterWhoseCaptorsNoLongerActCannotBeSubduedByThem()
    {
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor("ambush", KillRider),
                EffectScenario.Anchor("capture", """{ "kind": "changeState", "character": "walker", "state": "subdued", "byCompanyOf": "rider" }""")),
            seed: 1);

        Assert.Equal(CharacterState.Active, run.StateOf("walker"));
        Assert.Equal("capture", Assert.Single(run.SkippedEffects).Anchor);
    }

    [Fact]
    public void AnAnchorCanFreeASubduedCharacterWhoGetsAwayFromTheirCaptors()
    {
        // Both anchors fire on the first day, before the walker could try to escape by himself.
        var run = Run.Start(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor("capture", """{ "kind": "changeState", "character": "walker", "state": "subdued", "byCompanyOf": "rider" }"""),
                EffectScenario.Anchor("rescue", """{ "kind": "changeState", "character": "walker", "state": "active" }""")),
            seed: 1);
        run.SimulateTick();

        Assert.Equal(
            new StateChange(0, "walker", CharacterState.Subdued, CharacterState.Active, By: "riders"),
            run.StateChanges[^1]);
        Assert.Equal(["rider"], run.Companies.Single(c => c.Id == "riders").Members);
        Assert.Equal(new AtPlace("coldwell"), run.Companies.Single(c => c.Members.Contains("walker")).Position);
        Assert.Equal(
            ["23 September 3018: rescue fires.", "23 September 3018: The walker gets away from The riders."],
            run.Chronicle.Entries.Skip(3).Take(2).Select(e => e.Text));
    }

    [Fact]
    public void AnAnchorCanMakeACharacterGiveUpAndAnotherRestoreThem()
    {
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor("despair", """{ "kind": "changeState", "character": "friend", "state": "gaveUp" }"""),
                EffectScenario.Anchor(
                    "hope",
                    """{ "kind": "changeState", "character": "friend", "state": "active" }""",
                    """{ "kind": "dateWindow", "from": "25 September 3018" }""")),
            seed: 1);

        Assert.Equal(
            [
                new StateChange(0, "friend", CharacterState.Active, CharacterState.GaveUp),
                new StateChange(2, "friend", CharacterState.GaveUp, CharacterState.Active),
            ],
            run.StateChanges);
        Assert.Contains("23 September 3018: The friend gives up.", run.Chronicle.Entries.Select(e => e.Text));
        Assert.Contains("25 September 3018: The friend is restored.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ACharacterWhoGaveUpForGoodCannotBeRestored()
    {
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor("sailing", """{ "kind": "changeState", "character": "friend", "state": "gaveUp", "permanent": true }"""),
                EffectScenario.Anchor(
                    "hope",
                    """{ "kind": "changeState", "character": "friend", "state": "active" }""",
                    """{ "kind": "dateWindow", "from": "25 September 3018" }""")),
            seed: 1);

        Assert.Equal(CharacterState.GaveUp, run.StateOf("friend"));
        Assert.Equal("hope", Assert.Single(run.SkippedEffects).Anchor);
    }

    [Fact]
    public void ACharacterCorruptedByAnAnchorSwitchesSideAndLeavesTheirCompanions()
    {
        var run = Run.Complete(
            EffectScenario.Load(EffectScenario.Json(), EffectScenario.Anchor("whispers", """{ "kind": "changeState", "character": "friend", "state": "corrupted", "side": "evil" }""")),
            seed: 1);

        Assert.Equal(CharacterState.Corrupted, run.StateOf("friend"));
        Assert.Equal(TestSides.Evil, run.SideOf("friend"));
        Assert.Equal(["walker"], run.Companies.Single(c => c.Id == "walkers").Members);
        Assert.Contains("23 September 3018: the will of The friend fails.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void AChangeOfStateIsKnownToTheFactionsOfTheCharactersTheAnchorNames()
    {
        var run = Run.Complete(EffectScenario.Load(EffectScenario.Json(), EffectScenario.Anchor("ambush", KillWalker)), seed: 1);

        Assert.All(
            run.Chronicle.Entries.Skip(1).Take(2),
            e => Assert.Equal([EncounterScenario.Travellers, EncounterScenario.Hunters], e.KnownTo));
    }

    private const string KillWalker = """{ "kind": "changeState", "character": "walker", "state": "killed", "byCompanyOf": "rider" }""";

    private const string KillRider = """{ "kind": "changeState", "character": "rider", "state": "killed", "byCompanyOf": "champion" }""";
}
