using LotrTactics.Core.Items;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// An item's effects are scenario data (ADR-0005): each names its kind and carries its own values, such as how fast a
/// drain works and the will at which an item is claimed. A scenario in which a will can run out, or an item be claimed,
/// needs the templates for those entries.
/// </summary>
public class ItemEffectFileTests
{
    [Fact]
    public void ADrainCarriesItsRateAndAClaimItsThresholdInTheItemsData()
    {
        var scenario = Load(WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 0.75), WillScenario.Claim(willAtMost: 12.5)));

        Assert.Equal([new Drain(PerDay: 0.75), new Claim(WillAtMost: 12.5)], scenario.Item("trinket").Effects);
        Assert.Equal("{date}: the will of {character} fails.", scenario.Templates.Corrupted!.Text);
        Assert.Equal("{date}: {holder} claims {item} and will not give it up.", scenario.Templates.Claim!.Text);
    }

    [Theory]
    [InlineData("\"perDay\": 3", "\"perDay\": 0", "items[0].effects[0].perDay", "more than 0")]
    [InlineData("\"willAtMost\": 10", "\"willAtMost\": -1", "items[0].effects[1].willAtMost", "from 0 to 100")]
    [InlineData("\"willAtMost\": 10", "\"willAtMost\": 101", "items[0].effects[1].willAtMost", "from 0 to 100")]
    [InlineData("\"perDay\": 3", "\"perDay\": 3, \"pool\": \"hope\"", "pool", "")]
    [InlineData("the will of {character} fails", "the will of {character} fails at {place}", "templates.corrupted", "{place}")]
    [InlineData("{holder} claims {item}", "{character} claims {item}", "templates.claim", "{character}")]
    public void InvalidEffectsAndTemplatesAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Json(WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 3), WillScenario.Claim(willAtMost: 10)));

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(json, valid, invalid)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("drain", "corrupted", "a will can run out")]
    [InlineData("claim", "corrupted", "a will can run out")]
    [InlineData("claim", "claim", "an item has a claim effect")]
    public void AScenarioWhereAWillCanRunOutOrAnItemBeClaimedNeedsTheirTemplates(string effect, string template, string expectedReason)
    {
        string json = Json(WillScenario.Item("trinket", holder: "walker", effect == "drain" ? WillScenario.Drain(perDay: 3) : WillScenario.Claim()));
        string without = template == "corrupted"
            ? "\"corrupted\": \"{date}: the will of {character} fails.\", "
            : "\"claim\": \"{date}: {holder} claims {item} and will not give it up.\",";

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(json, without, "")));

        Assert.Contains($"templates.{template} is needed", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWillThatStartsSpentNeedsTheTemplateForAWillFailing()
    {
        string json = WillScenario.WithPools(EncounterScenario.Json(), "walker", "\"will\": 0");

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(json));

        Assert.Contains("templates.corrupted is needed", e.Message, StringComparison.Ordinal);
        Assert.Contains("characters[0].pools.will", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWhereNoWillCanRunOutNeedsNeitherTemplate()
    {
        var scenario = EncounterScenario.Load(ItemScenario.WithItems(
            WillScenario.WithPools(EncounterScenario.Json(), "walker", "\"will\": 1"), ItemScenario.Item("trinket", holder: "walker")));

        Assert.Null(scenario.Templates.Corrupted);
        Assert.Null(scenario.Templates.Claim);
    }

    private static string Json(string item) => WillScenario.WithItems(EncounterScenario.Json(), item);

    private static Scenario Load(string item) => EncounterScenario.Load(Json(item));
}
