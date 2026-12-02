using LotrTactics.Core.Anchors;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.LeaderScenario;
using static LotrTactics.Tests.Scenarios.ThreeSides;

namespace LotrTactics.Tests.Factions;

/// <summary>
/// Hostility that changes during a run is scenario data (spec "Sides and hostility"): an anchor's effect that makes two
/// sides hostile or ends their hostility, its precondition on whether two sides are hostile, and the templates for a
/// change of hostility load from the scenario file, and wrong ones are rejected, naming the field. The scenarios are the
/// three sides' war (<see cref="ThreeSides"/>).
/// </summary>
public class HostilityFileTests
{
    private static readonly Side Realm = new("realm", "the realm");

    private static readonly Side Ally = new("ally", "the allies");

    private static readonly Side Horde = new("horde", "the horde");

    private static readonly string Valid =
        TestScenario.WithAnchors(
            War(),
            Runs.EffectScenario.Anchor(
                "falling-out",
                SetHostility("realm", "ally", hostile: true) + ", " + SetHostility("horde", "ally", hostile: false),
                Hostility("ally", "realm", hostile: false) + ", " + Hostility("realm", "horde", hostile: true)));

    [Fact]
    public void ChangesOfHostilityPreconditionsOnItAndTheirTemplatesLoad()
    {
        var scenario = Load(Valid);

        var anchor = Assert.Single(scenario.Anchors);
        Assert.Equal([new SidesHostile(Ally, Realm, Hostile: false), new SidesHostile(Realm, Horde, Hostile: true)], anchor.Preconditions);
        Assert.Equal([new SetHostility(Realm, Ally, Hostile: true), new SetHostility(Horde, Ally, Hostile: false)], anchor.Effects);
        Assert.Equal(
            [("becomeHostile", "{date}: {side} and {otherSide} fall out."), ("makePeace", "{date}: {side} and {otherSide} make peace.")],
            new[] { scenario.Templates.BecomeHostile!, scenario.Templates.MakePeace! }.Select(t => (t.Kind, t.Text)));
    }

    [Theory]
    [InlineData("""["realm", "ally"], "hostile": true""", """["realm", "moon"], "hostile": true""", "anchors[0].effects[0].sides[1] names 'moon', which is not one of the scenario's sides ('realm', 'ally', 'horde').")]
    [InlineData("""["realm", "ally"], "hostile": true""", """["neutral", "ally"], "hostile": true""", "anchors[0].effects[0].sides[0] names 'neutral', which is not one of the scenario's sides ('realm', 'ally', 'horde').")]
    [InlineData("""["realm", "ally"], "hostile": true""", """["realm", "realm"], "hostile": true""", "anchors[0].effects[0].sides names 'realm' twice, but a side cannot be hostile to itself.")]
    [InlineData("""["realm", "ally"], "hostile": true""", """["realm"], "hostile": true""", "anchors[0].effects[0].sides must name two sides, but names 1.")]
    [InlineData("""["realm", "ally"], "hostile": true""", """["realm", "ally", "horde"], "hostile": true""", "anchors[0].effects[0].sides must name two sides, but names 3.")]
    [InlineData("""["realm", "ally"], "hostile": true""", """["realm", "ally"]""", "anchors[0].effects[0].hostile is needed: true for hostile, or false for at peace.")]
    [InlineData("""["realm", "ally"], "hostile": true }""", """["realm", "ally"], "hostile": "yes" }""", "$.anchors[0].effects[0].hostile")]
    [InlineData("""["realm", "ally"], "hostile": true""", """["realm", "ally"], "hostile": 1""", "$.anchors[0].effects[0].hostile")]
    [InlineData("""{ "kind": "setHostility", "sides": ["realm", "ally"], "hostile": true }""", """{ "kind": "setHostility", "hostile": true }""", "anchors[0].effects[0].sides must name two sides, but names 0.")]
    [InlineData("""["ally", "realm"], "hostile": false""", """["ally", "storm"], "hostile": false""", "anchors[0].preconditions[0].sides[1] names 'storm', which is not one of the scenario's sides ('realm', 'ally', 'horde').")]
    [InlineData("""["ally", "realm"], "hostile": false""", """["ally", "ally"], "hostile": false""", "anchors[0].preconditions[0].sides names 'ally' twice, but a side cannot be hostile to itself.")]
    [InlineData("""["ally", "realm"], "hostile": false }""", """["ally", "realm"], "hostile": "no" }""", "$.anchors[0].preconditions[0].hostile")]
    [InlineData("""["ally", "realm"], "hostile": false""", """["ally", "realm"]""", "anchors[0].preconditions[0].hostile is needed: true for hostile, or false for at peace.")]
    [InlineData("{side} and {otherSide} fall out.", "{side} and {faction} fall out.", "templates.becomeHostile: The template \"{date}: {side} and {faction} fall out.\" uses the slot {faction}")]
    public void BadDataFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        Assert.Contains(valid, Valid, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(ReplaceFirst(Valid, valid, invalid)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, "becomeHostile")]
    [InlineData(false, "makePeace")]
    public void AScenarioThatCanChangeHostilityNeedsTheTemplateForThatChangeNamingTheEffectThatNeedsIt(bool hostile, string key)
    {
        string json = ThreeSides.Armies(JsonWithPeople([], []));
        string anchors = Runs.EffectScenario.Anchor("fated", "") + ", " + Runs.EffectScenario.Anchor("pact", SetHostility("ally", "horde", hostile));

        var e = Assert.Throws<ScenarioException>(() => Load(json, anchors));

        Assert.Contains($"templates.{key} is needed, because of anchors[1].effects[0].", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioThatCannotChangeHostilityNeedsNeitherTemplate()
    {
        var scenario = Load(ThreeSides.Armies(JsonWithPeople([], [])), Runs.EffectScenario.Anchor("fated", "", Hostility("realm", "horde", hostile: true)));

        Assert.Null(scenario.Templates.BecomeHostile);
        Assert.Null(scenario.Templates.MakePeace);
    }

    [Fact]
    public void AScenarioThatOnlyMakesSidesHostileNeedsNoTemplateForMakingPeace()
    {
        string json = TestScenario.Replace(
            War(), "\"makePeace\": \"{date}: {side} and {otherSide} make peace.\",", "");

        var scenario = Load(json, Runs.EffectScenario.Anchor("falling-out", SetHostility("realm", "ally", hostile: true)));

        Assert.NotNull(scenario.Templates.BecomeHostile);
        Assert.Null(scenario.Templates.MakePeace);
    }

    private static string War() => WithHostilityTemplates(ThreeSides.Armies(JsonWithPeople([], [])));

    private static string ReplaceFirst(string json, string what, string with)
    {
        int at = json.IndexOf(what, StringComparison.Ordinal);
        return json[..at] + with + json[(at + what.Length)..];
    }
}
