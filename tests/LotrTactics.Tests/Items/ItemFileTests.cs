using LotrTactics.Core.Items;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// Items (design §5) are scenario data: each has a holder, one of the scenario's characters, and a list of effects that
/// later tickets fill in. The engine knows no item by name (ADR-0005).
/// </summary>
public class ItemFileTests
{
    [Fact]
    public void AnItemIsScenarioDataWithANameAHolderAndAListOfEffects()
    {
        var scenario = EncounterScenario.Load(ItemScenario.WithItems(
            EncounterScenario.Json(friend: new Stats()), ItemScenario.Item("trinket", holder: "walker"), ItemScenario.Item("token", holder: "friend")));

        Assert.Equal(["trinket", "token"], scenario.Items.Select(i => i.Id));
        var trinket = scenario.Item("trinket");
        Assert.Equal(("the trinket", "walker"), (trinket.Name, trinket.Holder));
        Assert.Empty(trinket.Effects);
        Assert.Equal("friend", scenario.Item("token").Holder);
    }

    [Theory]
    [InlineData("\"holder\": \"walker\"", "\"holder\": \"stranger\"", "items[0].holder", "stranger")]
    [InlineData("\"id\": \"trinket\"", "\"id\": \"token\"", "items[1].id", "unique")]
    [InlineData("\"holder\": \"walker\"", "\"holder\": \"walker\", \"effects\": [ { \"kind\": \"glow\" } ]", "items[0].effects", "")]
    [InlineData(ItemScenario.ItemTakenTemplate, "", "templates.itemTaken", "has items")]
    [InlineData("takes {item} from {character}", "takes {item} at {place}", "templates.itemTaken", "{place}")]
    public void InvalidItemsAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = ItemScenario.WithItems(
            EncounterScenario.Json(friend: new Stats()), ItemScenario.Item("trinket", holder: "walker"), ItemScenario.Item("token", holder: "friend"));

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(json, valid, invalid)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ \"item\": \"trinket\", \"holder\": \"friend\" }", "")]
    [InlineData("{ \"item\": \"bauble\", \"holder\": \"walker\" }", "factions[1].beliefs.holders[0].item names 'bauble'")]
    [InlineData("{ \"item\": \"trinket\", \"holder\": \"stranger\" }", "factions[1].beliefs.holders[0].holder names 'stranger'")]
    [InlineData("{ \"item\": \"trinket\", \"holder\": \"walker\" }, { \"item\": \"trinket\", \"holder\": \"friend\" }", "factions[1].beliefs.holders[1].item")]
    public void AFactionsStartingBeliefsAboutHoldersNameTheScenariosItemsAndCharacters(string holders, string expectedError)
    {
        string json = ItemScenario.Replace(
            ItemScenario.WithItems(EncounterScenario.Json(friend: new Stats()), ItemScenario.Item("trinket", holder: "walker")),
            "{ \"id\": \"hunters\",",
            $"{{ \"id\": \"hunters\", \"beliefs\": {{ \"holders\": [ {holders} ] }},");

        if (expectedError.Length == 0)
        {
            Assert.Equal([new ItemHolding("trinket", "friend")], EncounterScenario.Load(json).Factions[1].BelievedHolders);
            return;
        }

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(json));
        Assert.Contains(expectedError, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutItemsNeedsNoItemTemplate()
    {
        var scenario = EncounterScenario.Load(EncounterScenario.Json());

        Assert.Empty(scenario.Items);
        Assert.Null(scenario.Templates.ItemTaken);
    }
}
