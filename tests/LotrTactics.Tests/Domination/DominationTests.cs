using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Domination.DominationScenario;

namespace LotrTactics.Tests.Domination;

/// <summary>
/// A dominated character is subdued, held by their dominator at the same place (spec "Domination"): they don't act, make
/// no escape contest and stay where they are, leaving their company if it moves on. The scenarios are
/// <see cref="DominationScenario"/>s, where the king starts dominated by the counsellor at Ashford, travelling in the
/// court with his guard.
/// </summary>
public class DominationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ADominatedCharacterDoesNotActMakesNoEscapeContestAndDoesNotWalkFreeForWantOfCaptors(bool counsellorInTheCourt)
    {
        // The king would make for Coldwell. A captive in the court would walk free, with no captor of the opposed side
        // there, or with the counsellor travelling in it, would win any escape contest against him.
        string json = WithGoal(Json(), "king", "coldwell");
        if (counsellorInTheCourt)
        {
            json = TestScenario.Replace(json, "\"members\": [\"king\", \"guard\"], \"at\"", "\"members\": [\"king\", \"guard\", \"counsellor\"], \"at\"");
            json = TestScenario.Replace(json, "{ \"id\": \"counsel\", \"name\": \"The counsel\", \"members\": [\"counsellor\"], \"at\": \"ashford\" },", "");
        }

        json = TestScenario.Replace(json, "\"start\": \"23 September 3018\",", "\"start\": \"23 September 3018\",\n  \"contests\": { \"steepness\": 5 },");
        json = TestScenario.Replace(json, "{ \"id\": \"king\", \"name\": \"The king\"", "{ \"id\": \"king\", \"name\": \"The king\", \"ratings\": { \"stealth\": 10 }");
        json = TestScenario.Replace(json, "{ \"id\": \"guard\", \"name\": \"The guard\"", "{ \"id\": \"guard\", \"name\": \"The guard\", \"ratings\": { \"perception\": 1 }");
        json = TestScenario.Replace(json, "{ \"id\": \"counsellor\", \"name\": \"The counsellor\"", "{ \"id\": \"counsellor\", \"name\": \"The counsellor\", \"ratings\": { \"perception\": 1 }");

        foreach (ulong seed in Enumerable.Range(1, 20).Select(s => (ulong)s))
        {
            var run = Run.Complete(Load(json), seed);

            Assert.Equal((CharacterState.Subdued, "counsellor"), (run.StateOf("king"), run.DominatorOf("king")));
            Assert.Empty(run.StateChanges);
            Assert.Equal(new AtPlace("ashford"), run.Companies.CompanyOf("king")!.Position);
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Kind is "escape" or "departure");
        }
    }

    [Fact]
    public void ADominatedCharacterDoesNotCountForTheEndingRuleUntilTheyGoFree()
    {
        // The guard is killed on the first day, which leaves the dominated king the good side's only character, until the
        // counsellor is moved away on the third.
        var run = Run.Start(
            Load(Json(), TestScenario.On("23 September 3018", "murder", ChangeState("guard", "killed", byCompanyOf: "counsellor")), TestScenario.On("25 September 3018", "flight", Move("counsellor", "coldwell"))),
            seed: 1);

        run.SimulateTicks(2);
        Assert.Equal(0, run.LastStandOf(TestSides.Good));
        run.SimulateTick();

        Assert.Null(run.LastStandOf(TestSides.Good));
    }

    [Fact]
    public void WhenTheirCompanyMovesOnTheyStayBehindAlone()
    {
        var run = Run.Start(Load(WithGoal(Json(), "guard", "coldwell")), seed: 1);

        run.SimulateTick();

        var court = run.Companies.Single(c => c.Id == "court");
        Assert.Equal(["guard"], court.Members);
        Assert.IsType<OnRoute>(court.Position);
        var king = run.Companies.CompanyOf("king")!;
        Assert.Equal(["king"], king.Members);
        Assert.Equal((new AtPlace("ashford"), "The king"), (king.Position, king.Name));
        Assert.Equal((CharacterState.Subdued, "counsellor"), (run.StateOf("king"), run.DominatorOf("king")));
        Assert.Equal(["23 September 3018: The court set out from Ashford for Brookend."], run.Chronicle.Entries.Where(e => e.Kind == "departure").Select(e => e.Text));
    }

    [Fact]
    public void TheyGoFreeAtTheEndOfTheDayTheirDominatorLeavesByTheirOwnGoals()
    {
        var run = Run.Start(Load(WithGoal(Json(), "counsellor", "coldwell")), seed: 1);

        run.SimulateTick();

        Assert.Equal((CharacterState.Active, null), (run.StateOf("king"), run.DominatorOf("king")));
        Assert.Equal([new StateChange(0, "king", CharacterState.Subdued, CharacterState.Active)], run.StateChanges);
        Assert.Equal(["king", "guard"], run.Companies.Single(c => c.Id == "court").Members);
        var freed = Assert.Single(run.Chronicle.Entries, e => e.Kind == "dominationEnds");
        Assert.Equal("23 September 3018: The king is freed from the hold of The counsellor.", freed.Text);
        Assert.Equal([Realm, Horde], freed.KnownTo);
    }

    /// <summary>What befalls the counsellor on 25 September, each of which frees the king at the end of that day.</summary>
    public static TheoryData<string, string> TheDominatorGone => new()
    {
        { "moved away by an anchor", Move("counsellor", "dunmere") },
        { "killed", ChangeState("counsellor", "killed", byCompanyOf: "guard") },
        { "taken by the guard", ChangeState("counsellor", "subdued", byCompanyOf: "guard") },
        { "taken and carried off by the warden", ChangeState("counsellor", "subdued", byCompanyOf: "warden") },
    };

    [Theory]
    [MemberData(nameof(TheDominatorGone))]
    public void TheyGoFreeAtTheEndOfTheDayTheirDominatorIsMovedAwayKilledOrTaken(string because, string effect)
    {
        var run = Run.Start(Load(Json(), TestScenario.On("25 September 3018", "blow", effect)), seed: 1);

        run.SimulateTicks(2);
        Assert.Equal("counsellor", run.DominatorOf("king"));
        run.SimulateTick();

        Assert.True(run.StateOf("king") == CharacterState.Active, $"With the counsellor {because}, the king should go free.");
        Assert.Null(run.DominatorOf("king"));
        Assert.Contains(run.StateChanges, c => c == new StateChange(2, "king", CharacterState.Subdued, CharacterState.Active));
        Assert.Equal(
            "25 September 3018: The king is freed from the hold of The counsellor.",
            Assert.Single(run.Chronicle.Entries, e => e.Kind == "dominationEnds").Text);
    }

    [Fact]
    public void AnAnchorThatMakesThemActiveFreesThemWhereTheyStand()
    {
        // The counsellor stays at Ashford, so only the anchor frees the king.
        var run = Run.Start(Load(Json(), TestScenario.On("25 September 3018", "healing", ChangeState("king", "active"))), seed: 1);

        run.SimulateTicks(3);

        Assert.Equal((CharacterState.Active, null), (run.StateOf("king"), run.DominatorOf("king")));
        Assert.Equal([new StateChange(2, "king", CharacterState.Subdued, CharacterState.Active)], run.StateChanges);
        Assert.Equal(["king", "guard"], run.Companies.Single(c => c.Id == "court").Members);
        var entries = run.Chronicle.Entries.Where(e => e.Tick == 2).ToList();
        Assert.Equal(
            ["25 September 3018: healing fires.", "25 September 3018: The king is freed from the hold of The counsellor."],
            entries.Where(e => e.Kind is "anchor" or "dominationEnds" or "escape").Select(e => e.Text));
        Assert.Equal([Realm, Horde], entries.Single(e => e.Kind == "dominationEnds").KnownTo);
    }

    [Fact]
    public void TheEntryForADominationEndingCanNameThePlaceWhereTheFreedCharacterStands()
    {
        // Freed once by the counsellor leaving, and once by an anchor, the king both times at Ashford.
        string json = TestScenario.Replace(Json(), "is freed from the hold of {dominator}.", "is freed from the hold of {dominator} at {place}.");
        var byLeaving = Run.Start(Load(WithGoal(json, "counsellor", "coldwell")), seed: 1);
        var byAnchor = Run.Start(Load(json, TestScenario.On("25 September 3018", "healing", ChangeState("king", "active"))), seed: 1);

        byLeaving.SimulateTick();
        byAnchor.SimulateTicks(3);

        Assert.Equal(
            "23 September 3018: The king is freed from the hold of The counsellor at Ashford.",
            Assert.Single(byLeaving.Chronicle.Entries, e => e.Kind == "dominationEnds").Text);
        Assert.Equal(
            "25 September 3018: The king is freed from the hold of The counsellor at Ashford.",
            Assert.Single(byAnchor.Chronicle.Entries, e => e.Kind == "dominationEnds").Text);
    }

    [Fact]
    public void AnAnchorCanStillKillThemWhichEndsTheirDominationWithoutFreeingThem()
    {
        var run = Run.Complete(Load(Json(), TestScenario.On("25 September 3018", "murder", ChangeState("king", "killed", byCompanyOf: "counsellor"))), seed: 1);

        Assert.Equal((CharacterState.Killed, null), (run.StateOf("king"), run.DominatorOf("king")));
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Kind == "dominationEnds");
        Assert.Contains("25 September 3018: The king is killed by The counsel.", run.Chronicle.Entries.Select(e => e.Text));
    }
}
