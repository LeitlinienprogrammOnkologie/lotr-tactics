using LotrTactics.Core.Decisions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// An anchor can rewrite a character's goals (design §4, §7), and from the next day the company decides by the new ones.
/// The scenarios are on <see cref="TestScenario.TravelMap"/>, with the walkers at Ashford and the loner at Dunmere.
/// </summary>
public class AnchorGoalEffectTests
{
    [Fact]
    public void ACharacterWhoseGoalsAnAnchorRewritesStrivesForTheNewOnesFromTheNextDay()
    {
        const string sendWalker =
            """{ "kind": "rewriteGoals", "character": "walker", "goals": [ { "kind": "reachPlace", "place": "coldwell", "weight": 1 } ] }""";

        var run = Run.Complete(Scenario(walkerGoes: null, Anchor("errand", sendWalker)), seed: 1);

        Assert.Equal([new ReachPlaceGoal("coldwell", 1)], run.GoalsOf("walker"));
        Assert.Equal("reached", run.EndedBy);
        Assert.Equal(
            [
                "23 September 3018: errand fires.",
                "24 September 3018: The walkers set out from Ashford for Brookend.",
                "25 September 3018: The walkers arrive at Brookend.",
                "25 September 3018: The walkers set out from Brookend for Coldwell.",
                "26 September 3018: The walkers arrive at Coldwell.",
                "26 September 3018: The walker has reached Coldwell.",
            ],
            run.Chronicle.Entries.Skip(1).Select(e => e.Text));
    }

    [Fact]
    public void TheGoalsOfACharacterWhoIsKilledAreLeftAsTheyAre()
    {
        var run = Run.Complete(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor(
                    "ambush",
                    """
                    { "kind": "changeState", "character": "walker", "state": "killed", "byCompanyOf": "rider" },
                    { "kind": "rewriteGoals", "character": "walker", "goals": [ { "kind": "reachPlace", "place": "coldwell", "weight": 1 } ] }
                    """)),
            seed: 1);

        Assert.Empty(run.GoalsOf("walker"));
        Assert.Equal("walker", Assert.Single(run.SkippedEffects).Subject);
    }

    [Fact]
    public void ACharacterInTheGripOfALureWeighsTheGoalsTheyHaveNowAgainstIt()
    {
        // The friend's will of 10 feels the trinket's pull, but staying at Ashford weighs far more with them, until the
        // anchor takes that goal away on the first evening. From the next day, they try to take the trinket.
        string json = WillScenario.WithPools(EffectScenario.Json(WillScenario.Item("trinket", "walker", LureScenario.Lure(strength: 10))), "friend", "\"will\": 10");
        json = ItemScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    " + LureScenario.Template);
        json = LureScenario.WithGoal(json, "friend", """{ "kind": "reachPlace", "place": "ashford", "weight": 100 }""");
        var run = Run.Start(EffectScenario.Load(json, EffectScenario.Anchor("doubt", """{ "kind": "rewriteGoals", "character": "friend", "goals": [] }""")), seed: 1);

        run.SimulateTick();
        Assert.Empty(run.LureAttempts);
        run.SimulateTick();

        Assert.Equal(("friend", 1), (Assert.Single(run.LureAttempts).Character, run.LureAttempts[0].Tick));
    }

    private static string Anchor(string id, string effects) =>
        $$"""
        {
          "id": "{{id}}",
          "name": "the {{id}}",
          "probability": 1,
          "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
          "effects": [ {{effects}} ],
          "template": "{date}: {{id}} fires."
        }
        """;

    private static Scenario Scenario(string? walkerGoes, params string[] anchors) =>
        Load(TestScenario.TravelJson(walkerGoes, ends: TestScenario.Reaches("walker", "coldwell") + ",", withLoner: true), anchors);

    private static Scenario Load(string json, string[] anchors) =>
        TestScenario.Load(TestScenario.WithAnchors(json, anchors), TestScenario.TravelMap);
}
