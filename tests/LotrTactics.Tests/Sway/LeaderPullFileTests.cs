using LotrTactics.Core.Scenarios;
using static LotrTactics.Tests.Sway.SwayScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// The leader's pull is scenario data (spec "Faction leaders"): the <c>sway</c> section's <c>leaderPull</c> loads, a
/// default stands in when it is left out, and a wrong one is rejected, naming the field. A leader of a faction that isn't
/// fixed can move its disposition, so the scenario needs the templates for a change of side. The scenarios are
/// <see cref="SwayScenario"/>s.
/// </summary>
public class LeaderPullFileTests
{
    [Theory]
    [InlineData("\"leaderPull\": 7", 7)]
    [InlineData("\"leaderPull\": 0", 0)]
    public void TheLeadersPullLoadsFromTheSwaySection(string sway, int pull)
    {
        var scenario = Load(WithSway(Json(), sway));

        Assert.Equal(pull, scenario.Sway.LeaderPull);
    }

    [Fact]
    public void AScenarioWithNoSwaySectionOrNoLeadersPullInItPullsByFiveADay()
    {
        Assert.Equal(5, Load(Json()).Sway.LeaderPull);
        Assert.Equal(5, Load(WithSway(Json(), "")).Sway.LeaderPull);
    }

    [Theory]
    [InlineData("\"leaderPull\": -1", "sway.leaderPull must be 0 or more, but is -1.")]
    [InlineData("\"leaderPull\": 2.5", "$.sway.leaderPull")]
    [InlineData("\"leaderPull\": \"strong\"", "$.sway.leaderPull")]
    [InlineData("\"leaderPush\": 5", "'leaderPush'")]
    public void ABadLeadersPullFailsToLoadNamingTheField(string sway, string reason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(WithSway(Json(), sway)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("joinsGood")]
    [InlineData("joinsEvil")]
    [InlineData("fallsBackToNeutral")]
    public void AScenarioWithALeaderOfAFactionThatIsNotFixedNeedsTheTemplatesForAChangeOfSide(string key)
    {
        string line = SideTemplates.Split('\n').Single(l => l.Contains($"\"{key}\":", StringComparison.Ordinal)).Trim();
        string json = Json(fixedFactions: [West]).Replace(line, "", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(Led(json, West, Woodfolk)));

        Assert.Contains($"templates.{key} is needed, because of factions[2].leader.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWhoseOnlyLeaderLeadsAFixedFactionNeedsNoTemplatesForAChangeOfSide()
    {
        var scenario = Load(Led(Json(sideTemplates: false, fixedFactions: [West]), West));

        Assert.Null(scenario.Templates.JoinsGood);
        Assert.Null(scenario.Templates.JoinsEvil);
        Assert.Null(scenario.Templates.FallsBackToNeutral);
    }
}
