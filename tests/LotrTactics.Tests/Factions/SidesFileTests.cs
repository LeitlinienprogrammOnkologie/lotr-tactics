using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Factions;

/// <summary>
/// A scenario declares its sides, each with an id and a name, and which pairs of them are hostile (spec "Sides and
/// hostility", ADR-0009). Neutral is on no side, not a side of its own. A scenario may declare any number of sides, with
/// any pairs of them hostile.
/// </summary>
public class SidesFileTests
{
    private const string Declared =
        """
        "sides": [ { "id": "west", "name": "the West" }, { "id": "shadow", "name": "the Shadow" } ],
          "hostility": [ ["west", "shadow"] ],
        """;

    [Fact]
    public void AScenarioDeclaresItsSidesInOrderAndWhichAreHostile()
    {
        var scenario = TestScenario.Load(WithSides(Declared));

        var (west, shadow) = (new Side("west", "the West"), new Side("shadow", "the Shadow"));
        Assert.Equal([west, shadow], scenario.Sides.Declared);
        Assert.True(scenario.Sides.AreHostile(west, shadow));
        Assert.True(scenario.Sides.AreHostile(shadow, west));
        Assert.False(scenario.Sides.AreHostile(west, west));
        Assert.False(scenario.Sides.AreHostile(west, Side.Neutral));
        Assert.Equal([shadow], scenario.Sides.HostileTo(west));
        Assert.Empty(scenario.Sides.HostileTo(Side.Neutral));
        Assert.Equal(west, scenario.Sides.Named("west"));
    }

    [Fact]
    public void ARunAsksWhetherTwoSidesAreHostileAsTheScenarioDeclares()
    {
        var run = Core.Runs.Run.Start(TestScenario.Load(WithSides(Declared)), seed: 1);

        var (west, shadow) = (run.Scenario.Sides.Named("west"), run.Scenario.Sides.Named("shadow"));
        Assert.True(run.AreHostile(west, shadow));
        Assert.False(run.AreHostile(west, Side.Neutral));
        Assert.Equal([west], run.HostileTo(shadow));
    }

    [Theory]
    [InlineData("", "sides", "at least one side")]
    [InlineData("\"sides\": [],", "sides", "at least one side")]
    [InlineData(
        """ "sides": [ { "id": "neutral", "name": "Neutral" }, { "id": "shadow", "name": "the Shadow" } ], "hostility": [ ["neutral", "shadow"] ],""",
        "sides[0].id", "on no side")]
    [InlineData(
        """ "sides": [ { "id": "either", "name": "Either" }, { "id": "shadow", "name": "the Shadow" } ], "hostility": [ ["either", "shadow"] ],""",
        "sides[0].id", "any side")]
    [InlineData(
        """ "sides": [ { "id": "west", "name": "the West" }, { "id": "west", "name": "the Shadow" } ], "hostility": [ ["west", "west"] ],""",
        "sides[1].id", "'west'")]
    [InlineData(
        """ "sides": [ { "id": "west", "name": "the West" }, { "id": "shadow", "name": "the Shadow" } ], "hostility": [ ["west", "east"] ],""",
        "hostility[0][1]", "'east'")]
    [InlineData(
        """ "sides": [ { "id": "west", "name": "the West" }, { "id": "shadow", "name": "the Shadow" } ], "hostility": [ ["west"] ],""",
        "hostility[0]", "two sides")]
    [InlineData(
        """ "sides": [ { "id": "west", "name": "the West" }, { "id": "shadow", "name": "the Shadow" } ], "hostility": [ ["west", "west"] ],""",
        "hostility[0]", "hostile to itself")]
    [InlineData(
        """ "sides": [ { "id": "west", "name": "the West" }, { "id": "shadow", "name": "the Shadow" } ], "hostility": [ ["west", "shadow"], ["shadow", "west"] ],""",
        "hostility[1]", "hostility[0]")]
    public void BadSidesAreRejectedNamingTheField(string sides, string field, string reason)
    {
        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(WithSides(sides)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains($"{field} ", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioMayDeclareAnyNumberOfSidesWithAnyPairsOfThemHostile()
    {
        var one = TestScenario.Load(WithSides(""" "sides": [ { "id": "west", "name": "the West" } ],"""));
        var three = TestScenario.Load(WithSides(
            """ "sides": [ { "id": "west", "name": "the West" }, { "id": "north", "name": "the North" }, { "id": "shadow", "name": "the Shadow" } ], "hostility": [ ["west", "shadow"], ["shadow", "north"] ],"""));

        Assert.Equal(["west"], one.Sides.Declared.Select(s => s.Id));
        Assert.Empty(one.Sides.Hostility);
        var (west, north, shadow) = (three.Sides.Named("west"), three.Sides.Named("north"), three.Sides.Named("shadow"));
        Assert.False(three.Sides.AreHostile(west, north));
        Assert.Equal([west, north], three.Sides.HostileTo(shadow));
        Assert.Equal([shadow], three.Sides.HostileTo(north));
    }

    /// <summary><see cref="TestScenario.Json"/> with its sides replaced by <paramref name="sides"/>.</summary>
    private static string WithSides(string sides) =>
        TestScenario.Replace(TestScenario.Json("23 September 3018", "30 September 3018"), TestScenario.Sides, sides);
}
