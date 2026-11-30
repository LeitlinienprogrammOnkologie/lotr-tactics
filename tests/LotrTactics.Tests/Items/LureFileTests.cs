using LotrTactics.Core.Items;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// The lure effect is scenario data (ADR-0005): its strength, the item's power that pulls on those nearby, and its
/// range, how many travel days from the holder the pull reaches. A scenario with a lure needs the template for an
/// attempt to take the item.
/// </summary>
public class LureFileTests
{
    [Fact]
    public void ALureCarriesItsStrengthAndRangeInTheItemsData()
    {
        var scenario = EncounterScenario.Load(Json(WillScenario.Item("trinket", holder: "walker", LureScenario.Lure(strength: 2.5, range: 1.5))));

        Assert.Equal([new Lure(Strength: 2.5, Range: 1.5m)], scenario.Item("trinket").Effects);
        Assert.Equal("{date}: {character} tries to take {item} from {holder}.", scenario.Templates.LureAttempt!.Text);
    }

    [Theory]
    [InlineData("\"strength\": 3", "\"strength\": 0", "items[0].effects[0].strength", "more than 0")]
    [InlineData("\"range\": 1", "\"range\": -0.5", "items[0].effects[0].range", "0 or more")]
    [InlineData("from {holder}", "from {place}", "templates.lureAttempt", "{place}")]
    public void InvalidLuresAndTemplatesAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Json(WillScenario.Item("trinket", holder: "walker", LureScenario.Lure(strength: 3, range: 1)));

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(json, valid, invalid)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithALureNeedsTheTemplateForAnAttemptToTakeTheItem()
    {
        string json = Json(WillScenario.Item("trinket", holder: "walker", LureScenario.Lure(strength: 3)));

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(json, LureScenario.Template, "")));

        Assert.Contains("templates.lureAttempt is needed", e.Message, StringComparison.Ordinal);
        Assert.Contains("items[0].effects[0]", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutALureNeedsNoSuchTemplate()
    {
        var scenario = EncounterScenario.Load(WillScenario.WithItems(
            EncounterScenario.Json(), WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 1))));

        Assert.Null(scenario.Templates.LureAttempt);
    }

    private static string Json(string item) => LureScenario.WithItems(EncounterScenario.Json(), item);
}
