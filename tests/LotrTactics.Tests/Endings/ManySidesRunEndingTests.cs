using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using LotrTactics.Tests.Sway;

namespace LotrTactics.Tests.Endings;

/// <summary>
/// The ending rule over three sides in a run (design §10, spec "One seam: the run"). In a <see cref="ThreeSideScenario"/>
/// the west's warden stands for the sun, the east's raider for the storm and the woodfolk's elder for the moon, each the
/// only character on their side, and last stands last one day. <see cref="ManySidesEndingRuleTests"/> covers the rule's
/// cases tick by tick.
/// </summary>
public class ManySidesRunEndingTests
{
    [Theory]
    [InlineData("sun-wins", "raider", "elder")]
    [InlineData("storm-wins", "warden", "elder")]
    [InlineData("draw", "warden", "raider", "elder")]
    public void SidesFallingOnOneDayLeaveTheOneStillStandingTheWinAndNoneLeftIsADraw(string ending, params string[] givingUp)
    {
        // They give up on the first day, tick 0, so their sides' last stands close on tick 1.
        var run = Run.Complete(Load(SwayScenario.Anchor("despair", string.Join(", ", givingUp.Select(GiveUp)))), seed: 1);

        Assert.Equal((ending, 1), (run.EndedBy, run.Tick));
    }

    [Fact]
    public void TheRunGoesOnWhileTwoSidesStandAndASideRevivedInItsLastStandHasNotFallen()
    {
        // The elder gives up for good on the first day, so the moon falls on the second. The warden gives up that day, but
        // takes heart again on the next, in the sun's last stand, so the sun and the storm stand to the date end condition.
        var run = Run.Start(
            Load(
                SwayScenario.Anchor("despair", GiveUp("elder")),
                SwayScenario.Anchor("doubt", GiveUp("warden"), day: 24),
                SwayScenario.Anchor("hope", """{ "kind": "changeState", "character": "warden", "state": "active" }""", day: 25)),
            seed: 1);

        run.SimulateTicks(2);
        Assert.Equal((0, 1), (run.LastStandOf("moon"), run.LastStandOf("sun")));
        Assert.Null(run.EndedBy);

        run.SimulateTick();
        Assert.Null(run.LastStandOf("sun"));

        while (!run.IsOver)
        {
            run.SimulateTick();
        }

        Assert.Equal("deadline", run.EndedBy);
    }

    private static string GiveUp(string character) => $$"""{ "kind": "changeState", "character": "{{character}}", "state": "gaveUp" }""";

    private static Scenario Load(params string[] anchors)
    {
        string json = ThreeSideScenario.Json(woodfolk: """{ "moon": 80 }""");
        foreach (string side in new[] { "Sun", "Moon", "Storm" })
        {
            json = TestScenario.Replace(json, $"join the {side}.\" }}", $"join the {side}.\", \"wins\": \"{{date}}: the {side} wins.\" }}");
        }

        json = TestScenario.Replace(
            json,
            "\"endConditions\": [",
            """
            "endingRule": { "lastStandDays": 1, "templates": { "draw": "{date}: no side is left.", "undecided": "{date}: nothing is decided." } },
              "endConditions": [
            """);
        return SwayScenario.Load(json, anchors);
    }
}
