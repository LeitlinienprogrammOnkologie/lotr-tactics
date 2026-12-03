using LotrTactics.Core.Anchors;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Verdicts.VerdictScenario;

namespace LotrTactics.Tests.Verdicts;

/// <summary>
/// Verdict conditions are scenario data (design §10, spec "Verdicts"): each has an id, a side, conditions as an anchor's
/// preconditions are, and a template, and a bad one is rejected, naming the field. The scenarios are
/// <see cref="EffectScenario"/>s in which the walker holds the map, unless a test says otherwise.
/// </summary>
public class VerdictFileTests
{
    private const string MapDestroyed = """{ "kind": "itemDestruction", "item": "map", "destroyed": true }""";

    private const string HeldByTheRider = """{ "kind": "heldBy", "item": "map", "character": "rider", "held": true }""";

    private static readonly string Unmaking = TestScenario.On("25 September 3018", "unmaking", """{ "kind": "destroyItem", "item": "map" }""");

    [Fact]
    public void VerdictsLoadInTheirOrderWithConditionsFromThePreconditionsVocabulary()
    {
        var scenario = Load(
            [
                Verdict("map-unmade", "good", MapDestroyed + """, { "kind": "fired", "anchor": "unmaking" }"""),
                Verdict("map-lost", "evil", HeldByTheRider),
            ],
            Unmaking);

        Assert.Equal([("map-unmade", TestSides.Good), ("map-lost", TestSides.Evil)], scenario.Verdicts.Select(v => (v.Id, v.Side)));
        Assert.Equal([new ItemDestroyed("map", Destroyed: true), new AnchorFired("unmaking")], scenario.Verdicts[0].Conditions);
        Assert.Equal([new ItemHeldBy("map", "rider", Held: true)], scenario.Verdicts[1].Conditions);
    }

    [Fact]
    public void AScenarioThatListsNoneHasNoVerdicts() =>
        Assert.Empty(EffectScenario.Load(EffectScenario.Json()).Verdicts);

    [Theory]
    [InlineData("\"id\": \"map-lost\"", "\"id\": \"map-unmade\"", "verdicts[1].id must be present and unique, but is 'map-unmade'.")]
    [InlineData("\"id\": \"map-lost\"", "\"id\": \" \"", "verdicts[1].id must be present and unique, but is ' '.")]
    [InlineData("\"id\": \"map-lost\"", "\"id\": \"evil-wins\"", "verdicts[1].id is 'evil-wins', which is one of the scenario's endings (good-wins, evil-wins, draw, undecided, deadline).")]
    [InlineData("\"id\": \"map-lost\"", "\"id\": \"deadline\"", "verdicts[1].id is 'deadline', which is one of the scenario's endings (good-wins, evil-wins, draw, undecided, deadline).")]
    [InlineData("\"side\": \"evil\"", "\"side\": \"wicked\"", "verdicts[1].side names 'wicked', which is not one of the scenario's sides ('good', 'evil').")]
    [InlineData("\"side\": \"evil\"", "\"side\": \"neutral\"", "verdicts[1].side names 'neutral', which is not one of the scenario's sides ('good', 'evil').")]
    [InlineData(HeldByTheRider, "", "verdicts[1].conditions must have at least one condition.")]
    [InlineData("\"character\": \"rider\"", "\"character\": \"stranger\"", "verdicts[1].conditions[0].character names 'stranger', who is not one of the scenario's characters.")]
    [InlineData(HeldByTheRider, """{ "kind": "fired", "anchor": "unheard-of" }""", "verdicts[1].conditions[0].anchor names 'unheard-of', which is not one of the scenario's anchors.")]
    [InlineData(HeldByTheRider, """{ "kind": "armyAt", "army": "no-such", "place": "ashford" }""", "verdicts[1].conditions[0].army names 'no-such', which is not one of the scenario's armies.")]
    [InlineData(HeldByTheRider, """{ "kind": "unheardOf" }""", "$.verdicts[1].conditions[0]")]
    [InlineData("map-lost decides", "{place} decides", "verdicts[1].template: ")]
    [InlineData("\"side\": \"evil\", ", "", "missing required properties including: 'side'")]
    [InlineData("\"conditions\": [ " + HeldByTheRider + " ], ", "", "missing required properties including: 'conditions'")]
    [InlineData(", \"template\": \"{date}: map-lost decides the war.\"", "", "missing required properties including: 'template'")]
    public void ABadVerdictFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        string lost = Verdict("map-lost", "evil", HeldByTheRider);

        var e = Assert.Throws<ScenarioException>(
            () => Load([Verdict("map-unmade", "good", MapDestroyed), TestScenario.Replace(lost, valid, invalid)]));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AVerdictCanNameAnArmyTheScenarioFields()
    {
        string json = ArmyScenario.Json(armies: [ArmyScenario.Army("host", "east", at: "coldwell")]);

        var scenario = TestScenario.Load(
            WithVerdicts(json, Verdict("host-at-ashford", "evil", """{ "kind": "armyAt", "army": "host", "place": "ashford" }""")), TestScenario.TravelMap);

        Assert.Equal([new ArmyAt("host", "ashford")], scenario.Verdicts[0].Conditions);
    }

    private static Scenario Load(string[] verdicts, params string[] anchors) =>
        EffectScenario.Load(WithVerdicts(EffectScenario.Json(ItemScenario.Item("map", holder: "walker")), verdicts), anchors);
}
