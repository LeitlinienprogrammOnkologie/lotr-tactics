using LotrTactics.Core.Items;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>An item names its maker, and its returned to maker effect (design §5) says what their holding it again brings.</summary>
public class ReturnedToMakerFileTests
{
    private const string Valid = """ "maker": "rider", "effects": [ { "kind": "returnedToMaker", "strengthBy": 200, "moraleBy": 10, "hopeDrainPerDay": 1.5 } ] """;

    private const string GaveUp = "\"gaveUp\": \"{date}: {character} gives up.\",";

    [Fact]
    public void TheMakerAndTheEffectLoadFromTheItem()
    {
        var item = Load(Valid).Item("map");

        Assert.Equal("rider", item.Maker);
        Assert.Equal([new ReturnedToMaker(200, 10, 1.5)], item.Effects);
    }

    [Fact]
    public void EachOfWhatItBringsIsOptionalAndAnItemCanNameItsMakerAndDoNothing()
    {
        Assert.Equal([new ReturnedToMaker(0, 10, 0)], Load(TestScenario.Replace(Valid, "\"strengthBy\": 200, \"moraleBy\": 10, \"hopeDrainPerDay\": 1.5", "\"moraleBy\": 10")).Item("map").Effects);
        Assert.Equal("rider", Load(""" "maker": "rider" """).Item("map").Maker);
        Assert.Null(Load(""" "effects": [] """).Item("map").Maker);
    }

    [Theory]
    [InlineData("\"maker\": \"rider\"", "\"maker\": \"boatman\"", "items[0].maker names 'boatman', who is not one of the scenario's characters.")]
    [InlineData("\"maker\": \"rider\", ", "", "items[0].maker is needed, because of items[0].effects[0]: name the character who made the item.")]
    [InlineData("\"strengthBy\": 200", "\"strengthBy\": -1", "items[0].effects[0].strengthBy must be more than 0, but is -1.")]
    [InlineData("\"moraleBy\": 10", "\"moraleBy\": 0", "items[0].effects[0].moraleBy must be more than 0, but is 0.")]
    [InlineData("\"hopeDrainPerDay\": 1.5", "\"hopeDrainPerDay\": -1.5", "items[0].effects[0].hopeDrainPerDay must be more than 0, but is -1.5.")]
    [InlineData(
        ", \"strengthBy\": 200, \"moraleBy\": 10, \"hopeDrainPerDay\": 1.5",
        "",
        "items[0].effects[0] needs a \"strengthBy\", a \"moraleBy\" or a \"hopeDrainPerDay\".")]
    public void ABadMakerOrEffectFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(TestScenario.Replace(Valid, valid, invalid)));

        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEffectNeedsTheTemplateForTheItemsReturn()
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Valid, template: ""));

        Assert.Contains("templates.returnedToMaker is needed, because of items[0].effects[0].", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADrainOnHopeNeedsTheTemplateForGivingUpAndOneThatOnlyStrengthensDoesNot()
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Valid, edit: json => TestScenario.Replace(json, GaveUp, "")));

        Assert.Contains("templates.gaveUp is needed, because a hope can run out: items[0].effects[0] lowers it.", e.Message, StringComparison.Ordinal);
        Assert.Null(Load(TestScenario.Replace(Valid, ", \"hopeDrainPerDay\": 1.5", ""), edit: json => TestScenario.Replace(json, GaveUp, "")).Templates.GaveUp);
    }

    /// <summary>An <see cref="EffectScenario"/> with the map, held by the walker, whose other fields are <paramref name="fields"/>.</summary>
    private static Scenario Load(string fields, string template = "\"returnedToMaker\": \"{date}: {holder} holds {item} once more.\",", Func<string, string>? edit = null)
    {
        string json = TestScenario.Replace(
            EffectScenario.Json($$"""{ "id": "map", "name": "the map", "holder": "walker", {{fields}} }"""), "\"templates\": {", "\"templates\": {\n    " + template);
        return EffectScenario.Load(edit?.Invoke(json) ?? json);
    }
}
