using LotrTactics.Core.Decisions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Decisions;

namespace LotrTactics.Tests.Items;

/// <summary>
/// A hunt goal (design §7) names either a character or an item as its quarry. Hunting an item means following whoever
/// the hunter's faction believes holds it.
/// </summary>
public class ItemHuntGoalFileTests
{
    [Fact]
    public void AHuntGoalCanNameAnItemAsItsQuarry()
    {
        var scenario = ItemHuntScenario.Load(ItemHuntScenario.Json(HuntScenario.Json(walkerAt: "crossroads", staleAfter: 3, searchWidening: 0.5)));

        Assert.Equal([new HuntItemGoal("trinket", StaleAfter: 3, SearchWidening: 0.5, Weight: 1)], scenario.Character("rider").Goals);
    }

    [Theory]
    [InlineData("\"item\": \"bauble\",", "bauble")]
    [InlineData("\"item\": \"trinket\", \"character\": \"walker\",", "either")]
    [InlineData("", "either")]
    public void AHuntGoalNamesOneQuarryThatIsInTheScenario(string quarry, string expectedReason)
    {
        string json = ItemHuntScenario.Json(HuntScenario.Json(walkerAt: "crossroads"));

        var e = Assert.Throws<ScenarioException>(() => ItemHuntScenario.Load(
            ItemScenario.Replace(json, ItemHuntScenario.HuntsTheTrinket, $"\"kind\": \"hunt\", {quarry}")));

        Assert.Contains("characters[1].goals[0]", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }
}
