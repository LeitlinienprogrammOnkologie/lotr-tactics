using LotrTactics.Core.Items;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>An item's bound effect (design §5) names those it brings down, each once, and needs an entry for each.</summary>
public class BoundFileTests
{
    private const string Valid = """{ "kind": "bound", "characters": [ "rider", "friend" ], "factions": [ "hunters" ], "moraleLoss": 60 }""";

    private const string Templates =
        """ "boundKilled": "{date}: {character} dies with {item}.", "boundMoraleLost": "{date}: {army} quail at the end of {item}.", """;

    [Fact]
    public void BoundEffectsLoadFromTheItemsEffects()
    {
        // Two effects on one item, for armies that lose different amounts.
        var scenario = Load(Valid + """, { "kind": "bound", "factions": [ "travellers" ], "moraleLoss": 7.5 }""");

        var bound = scenario.Item("map").Effects.Cast<Bound>().ToList();
        Assert.Equal(["rider friend", ""], bound.Select(b => string.Join(' ', b.Characters)));
        Assert.Equal(["hunters", "travellers"], bound.Select(b => string.Join(' ', b.Factions)));
        Assert.Equal([60, 7.5], bound.Select(b => b.MoraleLoss));
    }

    [Theory]
    [InlineData("\"friend\"", "\"boatman\"", "items[0].effects[0].characters[1] names 'boatman', who is not one of the scenario's characters.")]
    [InlineData("\"hunters\"", "\"fishers\"", "items[0].effects[0].factions[0] names 'fishers', which is not one of the scenario's factions.")]
    [InlineData("\"friend\"", "\"rider\"", "items[0].effects[0].characters[1] names 'rider', who is bound to the item already.")]
    [InlineData(
        "\"moraleLoss\": 60 }",
        """ "moraleLoss": 60 }, { "kind": "bound", "factions": [ "travellers", "hunters" ], "moraleLoss": 5 }""",
        "items[0].effects[1].factions[1] names 'hunters', which is bound to the item already.")]
    [InlineData(", \"moraleLoss\": 60", "", "items[0].effects[0].moraleLoss is needed: how much morale each army of its factions loses.")]
    [InlineData("\"moraleLoss\": 60", "\"moraleLoss\": 0", "items[0].effects[0].moraleLoss must be more than 0, but is 0.")]
    [InlineData("\"factions\": [ \"hunters\" ], ", "", "items[0].effects[0].moraleLoss is only for a bound effect that names factions.")]
    [InlineData(
        "\"characters\": [ \"rider\", \"friend\" ], \"factions\": [ \"hunters\" ], \"moraleLoss\": 60",
        "\"characters\": []",
        "items[0].effects[0] must name at least one character or faction.")]
    public void ABadBoundEffectFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(TestScenario.Replace(Valid, valid, invalid)));

        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("boundKilled", """{ "kind": "bound", "characters": [ "rider" ] }""")]
    [InlineData("boundMoraleLost", """{ "kind": "bound", "factions": [ "hunters" ], "moraleLoss": 60 }""")]
    public void BoundCharactersAndFactionsEachNeedTheirTemplateAndNotTheOthers(string template, string effect)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(effect, templates: ""));
        Assert.Contains($"templates.{template} is needed, because of items[0].effects[0].", e.Message, StringComparison.Ordinal);

        string only = string.Join(", ", Templates.Split(", ").Where(t => t.Contains(template, StringComparison.Ordinal))).Trim().TrimEnd(',') + ",";
        Assert.Single(Load(effect, only).Items);
    }

    private static Scenario Load(string effects, string templates = Templates) =>
        EffectScenario.Load(TestScenario.Replace(
            EffectScenario.Json($$"""{ "id": "map", "name": "the map", "holder": "walker", "effects": [ {{effects}} ] }"""),
            "\"templates\": {",
            "\"templates\": {\n    " + templates));
}
