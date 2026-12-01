using LotrTactics.Core.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// A scenario's <c>battles</c> section gives the fortifications factor (design §9, §16), and a scenario with armies and
/// a fortified place needs the siege-begins template. Bad data fails to load, naming the field.
/// </summary>
public class SiegeFileTests
{
    [Theory]
    [InlineData("\"fortificationsFactor\": 0.5", "\"fortificationsFactor\": -0.5", "battles.fortificationsFactor", "must be 0 or more, but is -0.5")]
    [InlineData("\"siegeBegins\": \"{date}: the siege of {place} begins.\",", "", "templates.siegeBegins", "is needed, because the scenario has armies and a fortified place")]
    [InlineData("the siege of {place} begins", "the siege of {army} begins", "templates.siegeBegins", "{army}")]
    public void BadSiegeDataFailsToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Fortified("{ \"fortificationsFactor\": 0.5 }");
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutAFortifiedPlaceNeedsNoSiegeTemplate()
    {
        string json = Json(
                armies: [Army("guard", "west", "brookend"), Army("raiders", "east", "brookend")],
                places: [Place("brookend", owner: "west", fortifications: 0)])
            .Replace("\"siegeBegins\": \"{date}: the siege of {place} begins.\",", "", StringComparison.Ordinal);

        Assert.Equal(2, Load(json).Armies.Count);
    }

    [Fact]
    public void TheFortificationsFactorIsHalfAPointUnlessTheScenarioSaysOtherwise()
    {
        Assert.Equal(0.5, Load(Fortified("{ }")).Battles.FortificationsFactor);
        Assert.Equal(1.25, Load(Fortified("{ \"fortificationsFactor\": 1.25 }")).Battles.FortificationsFactor);
    }

    private static string Fortified(string battles) =>
        Json(
            armies: [Army("guard", "west", "brookend"), Army("raiders", "east", "brookend")],
            places: [Place("brookend", owner: "west", fortifications: 2)],
            battles: battles);
}
