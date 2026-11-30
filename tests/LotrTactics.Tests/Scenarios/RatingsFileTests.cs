using LotrTactics.Core.Characters;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Scenarios;

/// <summary>Characters carry the five ratings (design §5), from 1 to 10, read from scenario data.</summary>
public class RatingsFileTests
{
    private const string Friend = "{ \"id\": \"friend\", \"name\": \"The friend\"";

    [Fact]
    public void ACharacterCarriesTheFiveRatingsTheScenarioGivesThem()
    {
        var scenario = Load("""
            , "ratings": { "prowess": 3, "stealth": 8, "perception": 6, "leadership": 2, "persuasion": 10 }
            """);

        Assert.Equal(new Ratings(Prowess: 3, Stealth: 8, Perception: 6, Leadership: 2, Persuasion: 10), scenario.Character("friend").Ratings);
    }

    [Fact]
    public void ARatingTheDataLeavesOutIsFive()
    {
        var scenario = Load("""
            , "ratings": { "stealth": 1 }
            """);

        Assert.Equal(new Ratings(Prowess: 5, Stealth: 1, Perception: 5, Leadership: 5, Persuasion: 5), scenario.Character("friend").Ratings);
        Assert.Equal(new Ratings(5, 5, 5, 5, 5), scenario.Character("walker").Ratings);
    }

    [Theory]
    [InlineData("\"stealth\": 0", "characters[1].ratings.stealth", "from 1 to 10")]
    [InlineData("\"perception\": 11", "characters[1].ratings.perception", "from 1 to 10")]
    [InlineData("\"cunning\": 4", "cunning", "")]
    public void ARatingOutsideOneToTenOrUnknownIsRejectedWithItsLocation(string rating, string expectedLocation, string expectedReason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load($$""", "ratings": { {{rating}} }"""));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    /// <summary>Loads the travel scenario with <paramref name="friendsRatings"/> added to the friend's character.</summary>
    private static Scenario Load(string friendsRatings)
    {
        string json = TestScenario.TravelJson(walkerGoes: "coldwell");
        Assert.Contains(Friend, json, StringComparison.Ordinal);
        return TestScenario.Load(json.Replace(Friend, Friend + friendsRatings.Trim(), StringComparison.Ordinal), TestScenario.TravelMap);
    }
}
