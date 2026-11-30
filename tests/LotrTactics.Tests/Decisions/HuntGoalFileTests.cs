using LotrTactics.Core.Decisions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Decisions;

/// <summary>
/// A "hunt a character" goal (design §7) names its quarry and how the hunter treats its faction's beliefs about them:
/// for how many days a sighting stays fresh enough to ride for, and how many travel days the search around a stale one
/// widens by each day after that. Both are tuning values, so they live in scenario data.
/// </summary>
public class HuntGoalFileTests
{
    private const string Hunt = "\"kind\": \"hunt\", \"character\": \"walker\", \"staleAfter\": 2, \"searchWidening\": 1, \"weight\": 1";

    [Fact]
    public void AHuntGoalNamesItsQuarryHowLongASightingStaysFreshAndHowFastTheSearchWidens()
    {
        var scenario = HuntScenario.Load(HuntScenario.Json(walkerAt: "crossroads", staleAfter: 3, searchWidening: 0.5));

        Assert.Equal([new HuntGoal("walker", StaleAfter: 3, SearchWidening: 0.5, Weight: 1)], scenario.Character("rider").Goals);
    }

    [Theory]
    [InlineData("\"character\": \"walker\"", "\"character\": \"stranger\"", "stranger")]
    [InlineData("\"character\": \"walker\"", "\"character\": \"rider\"", "cannot hunt themselves")]
    [InlineData("\"staleAfter\": 2", "\"staleAfter\": -1", "staleAfter must be 0 or more")]
    [InlineData("\"searchWidening\": 1", "\"searchWidening\": 0", "searchWidening must be more than 0")]
    [InlineData("\"weight\": 1", "\"weight\": 0", "weight must be more than 0")]
    public void AnInvalidHuntGoalIsRejectedWithItsLocation(string valid, string invalid, string expectedReason)
    {
        string json = HuntScenario.Json(walkerAt: "crossroads");
        Assert.Contains(Hunt, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => HuntScenario.Load(json.Replace(Hunt, Hunt.Replace(valid, invalid, StringComparison.Ordinal), StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains("characters[1].goals[0]", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }
}
