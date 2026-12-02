using LotrTactics.Core.Scenarios;
using static LotrTactics.Tests.Sway.SwayScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// The places a faction cares about, and how far harm to them moves it, are scenario data (spec "Events", ADR-0005):
/// a faction's <c>cares</c> list and the <c>sway</c> section's <c>harmShift</c> load from the scenario file, and wrong
/// ones are rejected, naming the field. The scenarios are <see cref="SwayScenario"/>s.
/// </summary>
public class CaresFileTests
{
    [Fact]
    public void AFactionsCaresLoadAndAFactionWithoutThemCaresAboutNoPlace()
    {
        var scenario = Load(Json(cares: [(Woodfolk, ["dunmere", "brookend"]), (West, ["ashford"])]));

        Assert.Equal([["ashford"], [], ["dunmere", "brookend"]], scenario.Factions.Select(f => f.Cares));
    }

    [Theory]
    [InlineData("\"cares\": [\"dunmere\", \"brookend\"]", "\"cares\": [\"dunmere\", \"eastfold\"]", "factions[2].cares[1] names 'eastfold', which is not a place on the map 'Test map'.")]
    [InlineData("\"cares\": [\"dunmere\", \"brookend\"]", "\"cares\": [\"dunmere\", \"dunmere\"]", "factions[2].cares[1] names 'dunmere', which the faction cares about already.")]
    [InlineData("\"cares\": [\"dunmere\", \"brookend\"]", "\"cares\": \"dunmere\"", "$.factions[2].cares")]
    public void BadCaresFailToLoadNamingTheField(string valid, string invalid, string reason)
    {
        string json = Json(cares: [(Woodfolk, ["dunmere", "brookend"])]);
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionThatCaresAboutPlacesCanMoveSoTheScenarioNeedsTheTemplatesForAChangeOfSide()
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Json(sideTemplates: false, cares: [(East, ["coldwell"]), (Woodfolk, ["dunmere"])], fixedFactions: [East])));

        Assert.Contains("sides[0].templates.joins is needed, because of factions[2].cares.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFixedFactionThatCaresAboutPlacesCannotMoveSoTheScenarioNeedsNoTemplatesForAChangeOfSide()
    {
        var scenario = Load(Json(sideTemplates: false, cares: [(Woodfolk, ["dunmere"])], fixedFactions: [Woodfolk]));

        Assert.Empty(scenario.Templates.Joins);
        Assert.Equal(["dunmere"], scenario.Faction(Woodfolk).Cares);
    }

    [Fact]
    public void TheHarmShiftLoadsAndIsFiveWhenTheScenarioSetsNone()
    {
        Assert.Equal(12, Load(WithSway(Json(), "\"harmShift\": 12")).Sway.HarmShift);
        Assert.Equal(0, Load(WithSway(Json(), "\"harmShift\": 0")).Sway.HarmShift);
        Assert.Equal(5, Load(WithSway(Json(), "")).Sway.HarmShift);
        Assert.Equal(5, Load(Json()).Sway.HarmShift);
    }

    [Theory]
    [InlineData("-1", "sway.harmShift must be 0 or more, but is -1.")]
    [InlineData("2.5", "$.sway.harmShift")]
    [InlineData("\"much\"", "$.sway.harmShift")]
    public void ABadHarmShiftFailsToLoadNamingTheField(string harmShift, string reason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(WithSway(Json(), $"\"harmShift\": {harmShift}")));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }
}
