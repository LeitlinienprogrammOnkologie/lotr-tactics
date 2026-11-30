using LotrTactics.Core.Items;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// The worn effect is item data (ADR-0005): the stealth bonus the wearer gets, how much faster wearing drains their
/// will, the faction each use sends a signal to, and how much better that faction's eyes see the wearer. A scenario in
/// which an item can be worn needs the template for it.
/// </summary>
public class WornFileTests
{
    [Fact]
    public void TheStealthBonusTheExtraDrainTheFactionTheSignalGoesToAndHowMuchBetterItSeesTheWearerAreTheItemsData()
    {
        var scenario = Load(WillScenario.Item(
            "trinket", holder: "walker", WornScenario.Worn(stealthBonus: 6.5, extraDrain: 2.5, signalTo: "watchers", signalledBonus: 3.5)));

        Assert.Equal([new Worn(StealthBonus: 6.5, ExtraDrain: 2.5, SignalTo: "watchers", SignalledBonus: 3.5)], scenario.Item("trinket").Effects);
        Assert.Equal("{date}: {holder} puts on {item}.", scenario.Templates.Worn!.Text);
    }

    [Fact]
    public void LeftOutTheFactionTheSignalGoesToSeesTheWearerNoBetter()
    {
        var scenario = Load(WillScenario.Item("trinket", holder: "walker", WornScenario.Worn(stealthBonus: 6.5, extraDrain: 2.5, signalTo: "watchers")));

        Assert.Equal([new Worn(StealthBonus: 6.5, ExtraDrain: 2.5, SignalTo: "watchers", SignalledBonus: 0)], scenario.Item("trinket").Effects);
    }

    [Theory]
    [InlineData("\"stealthBonus\": 5", "\"stealthBonus\": 0", "items[0].effects[0].stealthBonus", "more than 0")]
    [InlineData("\"extraDrain\": 3", "\"extraDrain\": -1", "items[0].effects[0].extraDrain", "0 or more")]
    [InlineData("\"signalTo\": \"watchers\"", "\"signalTo\": \"elsewhere\"", "items[0].effects[0].signalTo", "'elsewhere'")]
    [InlineData("\"signalledBonus\": 2", "\"signalledBonus\": -1", "items[0].effects[0].signalledBonus", "0 or more")]
    [InlineData("{holder} puts on {item}", "{character} puts on {item}", "templates.worn", "{character}")]
    public void InvalidWornDataIsRejectedWithItsLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Json(WillScenario.Item(
            "trinket", holder: "walker", WornScenario.Worn(stealthBonus: 5, extraDrain: 3, signalTo: "watchers", signalledBonus: 2)));

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(json, valid, invalid)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithAnItemThatCanBeWornNeedsTheTemplateForPuttingItOn()
    {
        string json = Json(WillScenario.Item("trinket", holder: "walker", WornScenario.Worn(stealthBonus: 5, extraDrain: 0, signalTo: "watchers")));

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(json, WornScenario.Template, "")));

        Assert.Contains("templates.worn is needed", e.Message, StringComparison.Ordinal);
        Assert.Contains("items[0].effects[0]", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WearingThatDrainsTheWillNeedsTheTemplateForAWillFailingButWearingThatDoesNotDrainItDoesNot()
    {
        string drains = Json(WillScenario.Item("trinket", holder: "walker", WornScenario.Worn(stealthBonus: 5, extraDrain: 1, signalTo: "watchers")));
        string doesNot = Json(WillScenario.Item("trinket", holder: "walker", WornScenario.Worn(stealthBonus: 5, extraDrain: 0, signalTo: "watchers")));
        const string corrupted = "\"corrupted\": \"{date}: the will of {character} fails.\", ";

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(drains, corrupted, "")));
        var scenario = EncounterScenario.Load(ItemScenario.Replace(doesNot, corrupted, ""));

        Assert.Contains("templates.corrupted is needed", e.Message, StringComparison.Ordinal);
        Assert.Contains("items[0].effects[0]", e.Message, StringComparison.Ordinal);
        Assert.Null(scenario.Templates.Corrupted);
    }

    private static string Json(string item) => WornScenario.WithItems(EncounterScenario.Json(), item);

    private static Scenario Load(string item) => EncounterScenario.Load(Json(item));
}
