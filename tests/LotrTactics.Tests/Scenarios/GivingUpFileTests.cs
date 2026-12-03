using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// A character whose hope runs out gives up (design §5), so a scenario in which one can needs the template for it, as one
/// in which a will can run out needs the template for a will failing. Where no hope can run out, it needs none.
/// </summary>
public class GivingUpFileTests
{
    private const string GaveUp = "\"gaveUp\": \"{date}: {character} gives up.\",";

    [Fact]
    public void AnAnchorThatLowersAHopeNeedsTheTemplateForGivingUp()
    {
        string json = ItemScenario.Replace(EffectScenario.Json(), GaveUp, "");

        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(
            json,
            EffectScenario.Anchor("omen", effects: ""),
            EffectScenario.Anchor(
                "news",
                """
                { "kind": "adjustPool", "character": "friend", "pool": "hope", "by": 5 },
                { "kind": "adjustPool", "character": "friend", "pool": "hope", "by": -1 }
                """)));

        Assert.Contains("templates.gaveUp is needed, because a hope can run out: anchors[1].effects[1] lowers it.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AHopeThatStartsSpentNeedsTheTemplateForGivingUp()
    {
        string json = WillScenario.WithPools(EncounterScenario.Json(), "rider", "\"hope\": 0");

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(json));

        Assert.Contains("templates.gaveUp is needed, because a hope can run out: characters[1].pools.hope starts at 0.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWhereNoHopeCanRunOutNeedsNoTemplateForGivingUp()
    {
        // An anchor only raises a hope and lowers a will, an item drains only will, and the lowest hope starts at 1.
        string json = ItemScenario.Replace(
            WillScenario.WithPools(EffectScenario.Json(WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 4))), "walker", "\"hope\": 1"),
            GaveUp,
            "");

        var scenario = EffectScenario.Load(
            json,
            EffectScenario.Anchor(
                "news",
                """
                { "kind": "adjustPool", "character": "friend", "pool": "hope", "by": 5 },
                { "kind": "adjustPool", "character": "friend", "pool": "will", "by": -5, "corruptsTo": "evil" }
                """));

        Assert.Null(scenario.Templates.GaveUp);
    }
}
