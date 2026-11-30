using LotrTactics.Core.Characters;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// Characters carry the two pools (design §5), will and hope, from 0 to 100. Scenario data sets what they start at, and
/// a pool it leaves out starts full.
/// </summary>
public class PoolsFileTests
{
    private const string Friend = "{ \"id\": \"friend\", \"name\": \"The friend\"";

    [Fact]
    public void ACharacterStartsWithThePoolsTheScenarioGivesThem()
    {
        var scenario = Load("""
            , "pools": { "will": 40, "hope": 72.5 }
            """);

        Assert.Equal(new Pools(Will: 40, Hope: 72.5), scenario.Character("friend").Pools);
    }

    [Fact]
    public void APoolTheDataLeavesOutStartsFull()
    {
        var scenario = Load("""
            , "pools": { "will": 15 }
            """);

        Assert.Equal(new Pools(Will: 15, Hope: 100), scenario.Character("friend").Pools);
        Assert.Equal(new Pools(Will: 100, Hope: 100), scenario.Character("walker").Pools);
        Assert.Equal(scenario.Character("walker").Pools, Pools.Full);
    }

    [Theory]
    [InlineData("\"will\": -1", "characters[1].pools.will", "from 0 to 100")]
    [InlineData("\"hope\": 100.5", "characters[1].pools.hope", "from 0 to 100")]
    [InlineData("\"courage\": 50", "courage", "")]
    public void APoolOutsideZeroToHundredOrUnknownIsRejectedWithItsLocation(string pool, string expectedLocation, string expectedReason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load($$""", "pools": { {{pool}} }"""));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    /// <summary>Loads the travel scenario with <paramref name="friendsPools"/> added to the friend's character.</summary>
    private static Scenario Load(string friendsPools)
    {
        string json = TestScenario.TravelJson(walkerGoes: "coldwell");
        Assert.Contains(Friend, json, StringComparison.Ordinal);
        return TestScenario.Load(json.Replace(Friend, Friend + friendsPools.Trim(), StringComparison.Ordinal), TestScenario.TravelMap);
    }
}
