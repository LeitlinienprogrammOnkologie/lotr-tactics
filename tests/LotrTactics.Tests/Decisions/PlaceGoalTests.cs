using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Decisions;

/// <summary>
/// Characters strive to hold, capture and protect places, as armies do, and their companies make for those places and
/// stay there (design §7, spec "Goals"). The scenarios are <see cref="TestScenario.TravelJson"/>'s: the walker and the
/// friend travel together from Ashford, a day and a half from Brookend by road.
/// </summary>
public class PlaceGoalTests
{
    private const string WalkersGoals = "{ \"id\": \"walker\", \"name\": \"The walker\", \"goals\": [] }";

    [Theory]
    [InlineData("protectPlace")]
    [InlineData("capturePlace")]
    [InlineData("holdPlace")]
    public void ACompanyMakesForThePlaceAMemberProtectsCapturesOrHolds(string kind)
    {
        var run = Run.Start(Load(kind, "brookend"), seed: 1);

        run.SimulateTicks(4);

        Assert.Equal(new AtPlace("brookend"), Assert.Single(run.Companies).Position);
        Assert.Equal(
            ["24 September 3018: The walkers arrive at Brookend."],
            run.Chronicle.Entries.Select(e => e.Text).Where(t => t.Contains("arrive", StringComparison.Ordinal)));
    }

    [Fact]
    public void ACompanyStaysAtThePlaceAMemberHolds()
    {
        var run = Run.Start(Load("holdPlace", "ashford"), seed: 1);

        run.SimulateTicks(4);

        Assert.Equal(new AtPlace("ashford"), Assert.Single(run.Companies).Position);
    }

    private static Core.Scenarios.Scenario Load(string kind, string place)
    {
        string json = TestScenario.TravelJson(walkerGoes: null);
        Assert.Contains(WalkersGoals, json, StringComparison.Ordinal);
        return TestScenario.Load(
            json.Replace(
                WalkersGoals,
                $$"""{ "id": "walker", "name": "The walker", "goals": [{ "kind": "{{kind}}", "place": "{{place}}", "weight": 1 }] }""",
                StringComparison.Ordinal),
            TestScenario.TravelMap);
    }
}
