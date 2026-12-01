using LotrTactics.Core.Decisions;
using LotrTactics.Core.Scenarios;
using static LotrTactics.Tests.Sway.EnvoyScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// Envoys are scenario data (ADR-0005): a goal to sway a faction, a faction's resistance to envoys and the shift an
/// envoy's won contest brings load from the scenario file, and wrong ones are rejected, naming the field. The scenarios
/// are <see cref="EnvoyScenario"/>s.
/// </summary>
public class EnvoyFileTests
{
    [Fact]
    public void ASwayGoalAResistanceAndTheEnvoyShiftLoad()
    {
        var scenario = Load(Json([Herald with { Goals = SwayGoal(East, weight: 0.5) }], resistance: 7, sway: "\"envoyShift\": 12"));

        Assert.Equal([new SwayFactionGoal(Woodfolk, 1), new SwayFactionGoal(East, 0.5)], scenario.Character("herald").Goals);
        Assert.Equal([5, 5, 7], scenario.Factions.Select(f => f.Resistance));
        Assert.Equal(12, scenario.Sway.EnvoyShift);
    }

    [Fact]
    public void WithoutThemAFactionsResistanceIsFiveAndAnEnvoysWinShiftsItsDispositionByFive()
    {
        var scenario = Load(Json([Herald]));

        Assert.Equal([5, 5, 5], scenario.Factions.Select(f => f.Resistance));
        Assert.Equal(5, scenario.Sway.EnvoyShift);
        Assert.Equal(5, SwayScenario.Load(SwayScenario.Json()).Sway.EnvoyShift);
    }

    [Theory]
    [InlineData("\"faction\": \"woodfolk\"", "\"faction\": \"south\"", "characters[3].goals[0].faction names 'south', which is not one of the scenario's factions.")]
    [InlineData("\"resistance\": 7", "\"resistance\": 0", "factions[2].resistance must be from 1 to 10, but is 0.")]
    [InlineData("\"resistance\": 7", "\"resistance\": 11", "factions[2].resistance must be from 1 to 10, but is 11.")]
    [InlineData("\"resistance\": 7", "\"resistance\": 6.5", "$.factions[2].resistance")]
    [InlineData("\"envoyShift\": 12", "\"envoyShift\": -1", "sway.envoyShift must be 0 or more, but is -1.")]
    [InlineData("\"envoyShift\": 12", "\"envoyShift\": 2.5", "$.sway.envoyShift")]
    [InlineData("\"weight\": 1", "\"weight\": 0", "characters[3].goals[0].weight must be more than 0, but is 0.")]
    public void BadDataFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        string json = Json([Herald], resistance: 7, sway: "\"envoyShift\": 12");
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ASwayGoalOnAFixedFactionFailsToLoadNamingTheField()
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Json([Herald], fixedFactions: [Woodfolk])));

        Assert.Contains("characters[3].goals[0].faction names 'woodfolk', whose disposition is fixed, so no envoy can sway it.", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("south", "anchors[0].effects[0].goals[0].faction names 'south', which is not one of the scenario's factions.")]
    [InlineData("east", "anchors[0].effects[0].goals[0].faction names 'east', whose disposition is fixed, so no envoy can sway it.")]
    public void ASwayGoalAnAnchorGivesIsCheckedAsACharactersIs(string faction, string reason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Json([Herald], fixedFactions: [East]), Errand(faction)));

        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ASwayGoalAnAnchorGivesLoads()
    {
        var scenario = Load(Json([Herald]), Errand(East));

        var rewrite = Assert.IsType<Core.Anchors.RewriteGoals>(Assert.Single(Assert.Single(scenario.Anchors).Effects));
        Assert.Equal([new SwayFactionGoal(East, 1)], rewrite.Goals);
    }

    [Theory]
    [InlineData("joinsGood")]
    [InlineData("joinsEvil")]
    [InlineData("fallsBackToNeutral")]
    public void AScenarioWithAnEnvoyNeedsTheTemplatesForAChangeOfSide(string key)
    {
        string line = SwayScenario.SideTemplates.Split('\n').Single(l => l.Contains($"\"{key}\":", StringComparison.Ordinal)).Trim();

        var e = Assert.Throws<ScenarioException>(() => Load(Json([Herald]).Replace(line, "", StringComparison.Ordinal)));

        Assert.Contains($"templates.{key} is needed, because of characters[3].goals[0].", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEnvoyAnAnchorSendsNeedsThemToo()
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Json([Herald with { Sways = null }], sideTemplates: false), Errand(Woodfolk)));

        Assert.Contains("templates.joinsGood is needed, because of anchors[0].effects[0].goals[0].", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEnvoyToAFactionWithNoLeaderCanMoveNothingSoNeedsNoTemplatesForAChangeOfSide()
    {
        // The West and the East are fixed, so their leaders pull nothing either.
        var scenario = Load(Json([Herald], woodfolkLed: false, fixedFactions: [West, East], sideTemplates: false));

        Assert.Null(scenario.Templates.JoinsGood);
    }

    /// <summary>An anchor on the first day that gives the herald a goal to sway <paramref name="faction"/> instead.</summary>
    private static string Errand(string faction) =>
        SwayScenario.Anchor("errand", $$"""{ "kind": "rewriteGoals", "character": "herald", "goals": [ {{SwayGoal(faction)}} ] }""");

    /// <summary>A herald of the west at Ashford who strives to sway the woodfolk.</summary>
    private static Member Herald => new("herald", West, "ashford", Sways: Woodfolk);
}
