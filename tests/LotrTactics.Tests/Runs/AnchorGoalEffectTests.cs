using LotrTactics.Core.Decisions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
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
