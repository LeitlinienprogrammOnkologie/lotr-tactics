using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// The effects anchors apply (design §4) are scenario data (ADR-0005): they load from the scenario file, wrong ones are
/// rejected with where they are, and a scenario must have the templates its effects can need.
/// </summary>
public class AnchorEffectDataTests
{
    private const string Effects =
        """
        { "kind": "changeState", "character": "walker", "state": "subdued", "byCompanyOf": "rider" },
        { "kind": "changeState", "character": "friend", "state": "gaveUp", "permanent": true },
        { "kind": "transferItem", "item": "map", "from": "walker", "to": "friend", "byForce": true },
        { "kind": "destroyItem", "item": "map", "holder": "friend" },
        { "kind": "adjustPool", "character": "champion", "pool": "hope", "by": -12.5 },
        { "kind": "rewriteGoals", "character": "rider", "goals": [ { "kind": "hunt", "item": "map", "staleAfter": 2, "searchWidening": 1, "weight": 1 } ] },
        { "kind": "plantBelief", "faction": "hunters", "characters": ["walker", "friend"], "place": "dunmere" },
        { "kind": "plantBelief", "faction": "travellers", "item": "map", "holder": "rider" },
        { "kind": "plantBelief", "faction": "hunters", "characters": ["champion"] },
        { "kind": "plantBelief", "faction": "hunters", "item": "map" }
        """;

    private const string SkippedTemplate = "\"effectSkipped\": \"{date}: part of {anchor} comes to nothing for {subject}.\",";

    private static readonly (string Key, string Text)[] EffectTemplates =
    [
        ("effectSkipped", "{date}: {anchor} {subject}."),
        ("gaveUp", "{date}: {character}."),
        ("restored", "{date}: {character}."),
        ("subdued", "{date}: {character} {company}."),
        ("killed", "{date}: {character} {company}."),
        ("escape", "{date}: {character} {company}."),
        ("corrupted", "{date}: {character}."),
    ];

    private static string Json => EffectScenario.Json(ItemScenario.Item("map", holder: "walker"));

    [Fact]
    public void EachKindOfEffectLoadsInOrder()
    {
        var effects = EffectScenario.Load(Json, EffectScenario.Anchor("everything", Effects)).Anchors[0].Effects;

        Assert.Equal(new ChangeState("walker", CharacterState.Subdued, ByCompanyOf: "rider"), effects[0]);
        Assert.Equal(new ChangeState("friend", CharacterState.GaveUp, Permanent: true), effects[1]);
        Assert.Equal(new TransferItem("map", "friend", From: "walker", ByForce: true), effects[2]);
        Assert.Equal(new DestroyItem("map", Holder: "friend"), effects[3]);
        Assert.Equal(new AdjustPool("champion", Pool.Hope, -12.5), effects[4]);
        var rewrite = Assert.IsType<RewriteGoals>(effects[5]);
        Assert.Equal(("rider", new HuntItemGoal("map", 2, 1, 1)), (rewrite.Character, Assert.Single(rewrite.Goals)));
        var position = Assert.IsType<PlantPositionBelief>(effects[6]);
        Assert.Equal(("hunters", "dunmere"), (position.Faction, position.Place));
        Assert.Equal(["walker", "friend"], position.Characters);
        Assert.Equal(new PlantHolderBelief("travellers", "map", "rider"), effects[7]);
        Assert.Null(Assert.IsType<PlantPositionBelief>(effects[8]).Place);
        Assert.Equal(new PlantHolderBelief("hunters", "map"), effects[9]);
    }

    [Theory]
    [InlineData("\"state\": \"subdued\"", "\"state\": \"asleep\"", "anchors[0].effects[0].state", "asleep")]
    [InlineData(", \"byCompanyOf\": \"rider\"", "", "anchors[0].effects[0].byCompanyOf", "needed")]
    [InlineData("\"byCompanyOf\": \"rider\"", "\"byCompanyOf\": \"walker\"", "anchors[0].effects[0].byCompanyOf", "whose state changes")]
    [InlineData("\"byCompanyOf\": \"rider\"", "\"byCompanyOf\": \"stranger\"", "anchors[0].effects[0].byCompanyOf", "stranger")]
    [InlineData("\"state\": \"gaveUp\", \"permanent\": true", "\"state\": \"gaveUp\", \"permanent\": true, \"byCompanyOf\": \"rider\"", "anchors[0].effects[1].byCompanyOf", "only for")]
    [InlineData("\"state\": \"gaveUp\", \"permanent\": true", "\"state\": \"corrupted\", \"permanent\": true", "anchors[0].effects[1].permanent", "only for")]
    [InlineData("\"item\": \"map\", \"from\": \"walker\"", "\"item\": \"compass\", \"from\": \"walker\"", "anchors[0].effects[2].item", "compass")]
    [InlineData("\"from\": \"walker\", \"to\": \"friend\"", "\"from\": \"friend\", \"to\": \"friend\"", "anchors[0].effects[2].from", "also")]
    [InlineData("\"to\": \"friend\", \"byForce\"", "\"to\": \"stranger\", \"byForce\"", "anchors[0].effects[2].to", "stranger")]
    [InlineData("\"holder\": \"friend\" }", "\"holder\": \"stranger\" }", "anchors[0].effects[3].holder", "stranger")]
    [InlineData("\"pool\": \"hope\"", "\"pool\": \"luck\"", "anchors[0].effects[4].pool", "luck")]
    [InlineData("\"by\": -12.5", "\"by\": 0", "anchors[0].effects[4].by", "other than 0")]
    [InlineData("\"kind\": \"hunt\", \"item\": \"map\"", "\"kind\": \"hunt\", \"item\": \"compass\"", "anchors[0].effects[5].goals[0].item", "compass")]
    [InlineData("\"kind\": \"hunt\", \"item\": \"map\"", "\"kind\": \"hunt\", \"character\": \"rider\"", "anchors[0].effects[5].goals[0].character", "themselves")]
    [InlineData("\"faction\": \"hunters\", \"characters\": [\"walker\", \"friend\"]", "\"faction\": \"spies\", \"characters\": [\"walker\", \"friend\"]", "anchors[0].effects[6].faction", "spies")]
    [InlineData("\"characters\": [\"walker\", \"friend\"]", "\"characters\": []", "anchors[0].effects[6].characters", "at least one")]
    [InlineData("\"place\": \"dunmere\"", "\"place\": \"eastmoor\"", "anchors[0].effects[6].place", "eastmoor")]
    [InlineData("\"item\": \"map\", \"holder\": \"rider\"", "\"item\": \"map\", \"place\": \"dunmere\"", "anchors[0].effects[7]", "either")]
    [InlineData("\"characters\": [\"champion\"]", "\"characters\": [\"champion\"], \"item\": \"map\"", "anchors[0].effects[8]", "either")]
    [InlineData("\"kind\": \"destroyItem\"", "\"kind\": \"vanishItem\"", "vanishItem", "")]
    public void InvalidEffectsAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string anchor = EffectScenario.Anchor("everything", Effects);
        Assert.Contains(valid, anchor, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(
            () => EffectScenario.Load(Json, EffectScenario.Anchor("everything", Effects.Replace(valid, invalid, StringComparison.Ordinal))));

        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("effectSkipped", """{ "kind": "leaveCompany", "character": "friend" }""")]
    [InlineData("gaveUp", """{ "kind": "changeState", "character": "friend", "state": "gaveUp" }""")]
    [InlineData("restored", """{ "kind": "changeState", "character": "friend", "state": "active" }""")]
    [InlineData("subdued", """{ "kind": "changeState", "character": "friend", "state": "subdued", "byCompanyOf": "loner" }""")]
    [InlineData("escape", """{ "kind": "changeState", "character": "friend", "state": "subdued", "byCompanyOf": "loner" }""")]
    [InlineData("killed", """{ "kind": "changeState", "character": "friend", "state": "killed", "byCompanyOf": "loner" }""")]
    [InlineData("corrupted", """{ "kind": "changeState", "character": "friend", "state": "corrupted", "side": "evil" }""")]
    [InlineData("corrupted", """{ "kind": "adjustPool", "character": "friend", "pool": "will", "by": -1, "corruptsTo": "evil" }""")]
    public void AScenarioNeedsTheTemplatesItsEffectsCanNeed(string template, string effect)
    {
        // A scenario with nobody on a side has none of the templates for changes of state, unless the test gives them.
        string templates = string.Concat(EffectTemplates.Where(t => t.Key != template).Select(t => $"\"{t.Key}\": \"{t.Text}\", "));
        string json = ItemScenario.Replace(TestScenario.TravelJson(walkerGoes: null, withLoner: true), SkippedTemplate, "");
        json = ItemScenario.Replace(json, "\"templates\": {", "\"templates\": { " + templates);
        json = TestScenario.WithAnchors(json, EffectScenario.Anchor("anchor", effect));

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(json, TestScenario.TravelMap));

        Assert.Contains($"templates.{template} is needed", e.Message, StringComparison.Ordinal);
        Assert.Contains("anchors[0].effects[0]", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithAnchorsButNoEffectsNeedsNoTemplateForSkippedEffects()
    {
        string json = ItemScenario.Replace(TestScenario.TravelJson(walkerGoes: null), SkippedTemplate, "");

        var scenario = TestScenario.Load(TestScenario.WithAnchors(json, EffectScenario.Anchor("omen", effects: "")), TestScenario.TravelMap);

        Assert.Null(scenario.Templates.EffectSkipped);
    }

    [Fact]
    public void TheTemplateForASkippedEffectCanNameTheAnchorAndTheSubjectButNothingElse()
    {
        string json = EffectScenario.Json().Replace("{date}: part of {anchor} comes to nothing for {subject}.", "{date}: {anchor} misses {character}.", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => EffectScenario.Load(json, EffectScenario.Anchor("omen", """{ "kind": "leaveCompany", "character": "friend" }""")));

        Assert.Contains("templates.effectSkipped", e.Message, StringComparison.Ordinal);
        Assert.Contains("{character}", e.Message, StringComparison.Ordinal);
    }
}
