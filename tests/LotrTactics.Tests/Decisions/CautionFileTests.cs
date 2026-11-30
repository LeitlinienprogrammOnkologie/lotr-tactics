using LotrTactics.Core.Decisions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Decisions;

/// <summary>
/// How a character weighs danger against their goals (design §7) is scenario data: a caution, which says how many
/// travel days they would go out of their way for each point of a route's danger and for each hunter believed near a
/// route, and route preferences, which lean them towards or away from particular routes (design §4).
/// </summary>
public class CautionFileTests
{
    [Fact]
    public void ACautionNamesTheFactionsThatHuntTheCharacterAndHowMuchDangerAndHuntersWeigh()
    {
        var scenario = WaryScenario.Load(WaryScenario.Json(
            hunters: WaryScenario.HuntersOf(weight: 3.5, staleAfter: 4), dangerWeight: 0.25));

        var caution = scenario.Character("walker").Caution;

        Assert.Equal(0.25m, caution.DangerWeight);
        Assert.Equal([WaryScenario.Hunters], caution.HunterFactions);
        Assert.Equal(3.5m, caution.HunterWeight);
        Assert.Equal(4, caution.StaleAfter);
    }

    [Fact]
    public void ACharacterWithoutACautionOrRoutePreferencesWeighsRoutesByTheirTravelDaysAlone()
    {
        var scenario = WaryScenario.Load(WaryScenario.Json());

        Assert.Equal(Caution.None, scenario.Character("rider").Caution);
        Assert.Empty(scenario.Character("rider").RoutePreferences);
        Assert.Equal((0m, 0m), (scenario.Character("walker").Caution.DangerWeight, scenario.Character("walker").Caution.HunterWeight));
    }

    [Fact]
    public void RoutePreferencesNameARouteAndTheFactorItsTravelDaysCountFor()
    {
        var scenario = WaryScenario.Load(WaryScenario.Json(
            routePreferences: $"{WaryScenario.Prefers("fork-greenwood", 0.5)}, {WaryScenario.Prefers("fork-midway", 1.5)}"));

        Assert.Equal(
            [new RoutePreference("fork-greenwood", 0.5m), new RoutePreference("fork-midway", 1.5m)],
            scenario.Character("walker").RoutePreferences);
    }

    [Theory]
    [InlineData("\"factions\": [\"hunters\"]", "\"factions\": [\"strangers\"]", "caution.hunters.factions names 'strangers'")]
    [InlineData("\"weight\": 3", "\"weight\": -1", "caution.hunters.weight must be 0 or more")]
    [InlineData("\"staleAfter\": 2", "\"staleAfter\": -1", "caution.hunters.staleAfter must be 0 or more")]
    [InlineData(", \"staleAfter\": 2", "", "staleAfter")]
    [InlineData("\"dangerWeight\": 0.5", "\"dangerWeight\": -1", "caution.dangerWeight must be 0 or more")]
    [InlineData("\"route\": \"fork-midway\"", "\"route\": \"nowhere\"", "routePreferences[1].route names 'nowhere'")]
    [InlineData("\"route\": \"fork-midway\"", "\"route\": \"fork-greenwood\"", "routePreferences[1].route names 'fork-greenwood', which the character already has")]
    [InlineData("\"factor\": 1.5", "\"factor\": 0", "routePreferences[1].factor must be more than 0")]
    public void AnInvalidCautionOrRoutePreferenceIsRejectedWithItsLocation(string valid, string invalid, string expectedReason)
    {
        string json = WaryScenario.Json(
            hunters: WaryScenario.HuntersOf(),
            dangerWeight: 0.5,
            routePreferences: $"{WaryScenario.Prefers("fork-greenwood", 0.5)}, {WaryScenario.Prefers("fork-midway", 1.5)}");
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => WaryScenario.Load(ReplaceFirst(json, valid, invalid)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
        if (expectedReason.Contains('.', StringComparison.Ordinal))
        {
            Assert.Contains("characters[0]." + expectedReason, e.Message, StringComparison.Ordinal);
        }
    }

    private static string ReplaceFirst(string text, string old, string replacement)
    {
        int at = text.IndexOf(old, StringComparison.Ordinal);
        return text[..at] + replacement + text[(at + old.Length)..];
    }
}
