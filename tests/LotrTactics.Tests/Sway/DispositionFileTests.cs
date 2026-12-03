using LotrTactics.Core.Anchors;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Sway.SwayScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// What moves a disposition is scenario data (ADR-0005): a faction marked fixed, an anchor's effect that shifts a
/// disposition, an anchor's precondition on a faction's side, and the templates for a change of side load from the
/// scenario file, and wrong ones are rejected, naming the field. The scenarios are <see cref="SwayScenario"/>s.
/// </summary>
public class DispositionFileTests
{
    [Fact]
    public void FixedFactionsShiftsAndSidePreconditionsLoad()
    {
        var scenario = Load(Valid);

        Assert.Equal([false, true, false], scenario.Factions.Select(f => f.Fixed));
        var anchor = Assert.Single(scenario.Anchors);
        Assert.Equal([new FactionOnSide(Woodfolk, Side.Neutral), new FactionOnSide(West, TestSides.Good)], anchor.Preconditions);
        Assert.Equal([new ShiftDisposition(Woodfolk, TestSides.Good, 25), new ShiftDisposition(East, TestSides.Good, -10)], anchor.Effects);
        Assert.Equal(
            [("joins:good", "{date}: {faction} join the good side."), ("joins:evil", "{date}: {faction} join the evil side."), ("fallsBackToNeutral", "{date}: {faction} fall back to neutral.")],
            new[] { scenario.Templates.Joins["good"], scenario.Templates.Joins["evil"], scenario.Templates.FallsBackToNeutral! }.Select(t => (t.Kind, t.Text)));
    }

    [Theory]
    [InlineData("\"faction\": \"woodfolk\", \"toward\"", "\"faction\": \"south\", \"toward\"", "anchors[0].effects[0].faction names 'south', which is not one of the scenario's factions.")]
    [InlineData("\"by\": 25", "\"by\": 0", "anchors[0].effects[0].by must be a whole number more than 0, but is 0.")]
    [InlineData("\"by\": 25", "\"by\": -25", "anchors[0].effects[0].by must be a whole number more than 0, but is -25.")]
    [InlineData("\"toward\": \"good\", \"by\": 25", "\"by\": 25", "anchors[0].effects[0] must name the side it moves the faction toward or away from in one of toward and awayFrom.")]
    [InlineData("\"toward\": \"good\", \"by\": 25", "\"toward\": \"good\", \"awayFrom\": \"evil\", \"by\": 25", "anchors[0].effects[0] must name the side it moves the faction toward or away from in one of toward and awayFrom.")]
    [InlineData("\"toward\": \"good\", \"by\": 25", "\"toward\": \"wavering\", \"by\": 25", "anchors[0].effects[0].toward names 'wavering', which is not one of the scenario's sides ('good', 'evil').")]
    [InlineData("\"awayFrom\": \"good\", \"by\": 10", "\"awayFrom\": \"neutral\", \"by\": 10", "anchors[0].effects[1].awayFrom names 'neutral', which is not one of the scenario's sides ('good', 'evil').")]
    [InlineData("\"by\": 25", "\"by\": 2.5", "$.anchors[0].effects[0].by")]
    [InlineData("\"by\": 25", "\"by\": \"much\"", "$.anchors[0].effects[0].by")]
    [InlineData("\"faction\": \"woodfolk\", \"side\": \"neutral\"", "\"faction\": \"south\", \"side\": \"neutral\"", "anchors[0].preconditions[0].faction names 'south', which is not one of the scenario's factions.")]
    [InlineData("\"side\": \"neutral\"", "\"side\": \"wavering\"", "anchors[0].preconditions[0].side names 'wavering', which is not one of the scenario's sides ('good', 'evil') or \"neutral\".")]
    [InlineData("\"fixed\": true", "\"fixed\": \"yes\"", "$.factions[1].fixed")]
    [InlineData("{faction} join the good side.", "{faction} join {side}.", "sides[0].templates.joins: The template \"{date}: {faction} join {side}.\" uses the slot {side}")]
    public void BadDataFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        Assert.Contains(valid, Valid, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(Valid.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("sides[0].templates.joins")]
    [InlineData("sides[1].templates.joins")]
    [InlineData("templates.fallsBackToNeutral")]
    public void AScenarioThatCanMoveADispositionNeedsTheTemplatesForAChangeOfSide(string key)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(WithoutSideTemplate(Json(), key), Anchor("swaying", Shift(Woodfolk, +5))));

        Assert.Contains($"{key} is needed, because of anchors[0].effects[0].", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWhereNothingCanMoveADispositionNeedsNoTemplatesForAChangeOfSide()
    {
        var scenario = Load(
            Json(fixedFactions: [Woodfolk], sideTemplates: false),
            Anchor("waiting", "", preconditions: OnSide(West, "good")),
            Anchor("unmoved", Shift(Woodfolk, +5)));

        Assert.Empty(scenario.Templates.Joins);
        Assert.Null(scenario.Templates.FallsBackToNeutral);
    }

    [Fact]
    public void ADispositionOfOneNumberIsTowardTheFirstSideAndItsNegativeTowardTheSecond()
    {
        var scenario = Load(Json(west: 80, east: -100, woodfolk: 0));

        Assert.Equal(
            [(80, -80), (-100, 100), (0, 0)],
            scenario.Factions.Select(f => (f.Dispositions.Toward(TestSides.Good), f.Dispositions.Toward(TestSides.Evil))));
        Assert.Equal(Dispositions.None, scenario.Factions[2].Dispositions);
    }

    [Fact]
    public void DispositionsTowardEachSideLoadWithASideLeftOutAtZero()
    {
        string json = ThreeSideScenario.Json(west: """{ "sun": 70, "storm": -20 }""", woodfolk: "{}");
        json = TestScenario.Replace(json, "{ \"id\": \"elder\", \"name\": \"The elder\" }", "{ \"id\": \"elder\", \"name\": \"The elder\" }, { \"id\": \"hermit\", \"name\": \"The hermit\", \"dispositions\": { \"moon\": 65 } }");

        json = TestScenario.Replace(json, "\"members\": [\"elder\"], \"at\": \"dunmere\" }", "\"members\": [\"elder\"], \"at\": \"dunmere\" }, { \"id\": \"hermitage\", \"name\": \"The hermit alone\", \"members\": [\"hermit\"], \"at\": \"brookend\" }");

        var scenario = Load(json);

        Assert.Equal((70, 0, -20), Leaning(scenario.Factions[0].Dispositions));
        Assert.Equal((0, 0, 80), Leaning(scenario.Factions[1].Dispositions));
        Assert.Equal(Dispositions.None, scenario.Factions[2].Dispositions);
        Assert.Equal((0, 65, 0), Leaning(scenario.Character("hermit").Dispositions));
        Assert.Equal(ThreeSideScenario.Moon, scenario.SideOf("hermit"));

        static (int, int, int) Leaning(Dispositions d) => (d.Toward(ThreeSideScenario.Sun), d.Toward(ThreeSideScenario.Moon), d.Toward(ThreeSideScenario.Storm));
    }

    [Theory]
    [InlineData("""{ "dusk": 10 }""", "factions[2].dispositions.dusk is toward 'dusk', which is not one of the scenario's sides ('sun', 'moon', 'storm').")]
    [InlineData("""{ "neutral": 10 }""", "factions[2].dispositions.neutral is toward 'neutral', which is not one of the scenario's sides ('sun', 'moon', 'storm').")]
    [InlineData("""{ "moon": 101 }""", "factions[2].dispositions.moon must be from -100 to 100, but is 101.")]
    [InlineData("""{ "moon": -101 }""", "factions[2].dispositions.moon must be from -100 to 100, but is -101.")]
    [InlineData("""{ "moon": 2.5 }""", "$.factions[2].dispositions")]
    public void BadDispositionsTowardEachSideFailToLoadNamingTheField(string dispositions, string reason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(ThreeSideScenario.Json(woodfolk: dispositions)));

        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADispositionOfOneNumberLoadsOnlyWithExactlyTwoSidesHostileToEachOther()
    {
        string three = TestScenario.Replace(ThreeSideScenario.Json(), "\"dispositions\": {}", "\"disposition\": 40");
        string twoAtPeace = TestScenario.Replace(Json(), "\"hostility\": [ [\"good\", \"evil\"] ],", "");

        Assert.Contains(
            "factions[2].disposition is one number, which only a scenario with exactly two sides, hostile to each other, can have: give factions[2].dispositions toward each side instead.",
            Assert.Throws<ScenarioException>(() => Load(three)).Message,
            StringComparison.Ordinal);
        Assert.Contains("factions[0].disposition is one number", Assert.Throws<ScenarioException>(() => Load(twoAtPeace)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionGivesEitherOneNumberOrItsDispositionsTowardEachSideNotBoth()
    {
        string json = TestScenario.Replace(Json(), "\"disposition\": 40", "\"disposition\": 40, \"dispositions\": { \"good\": 40 }");

        var e = Assert.Throws<ScenarioException>(() => Load(json));

        Assert.Contains("factions[2].disposition and factions[2].dispositions cannot both be given: give one.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyAFactionlessCharacterCarriesDispositionsOfTheirOwn()
    {
        string json = TestScenario.Replace(ThreeSideScenario.Json(), "{ \"id\": \"elder\", \"name\": \"The elder\" }", "{ \"id\": \"elder\", \"name\": \"The elder\", \"dispositions\": { \"sun\": 10 } }");

        var e = Assert.Throws<ScenarioException>(() => Load(json));

        Assert.Contains("characters[2].dispositions is only for a character in no faction, but 'elder' shares the dispositions of the faction 'woodfolk'.", e.Message, StringComparison.Ordinal);
    }

    private static string Valid =>
        TestScenario.WithAnchors(
            Json(fixedFactions: [East]),
            Anchor("swaying", $"{Shift(Woodfolk, 25)}, {Shift(East, -10)}", preconditions: $"{OnSide(Woodfolk, "neutral")}, {OnSide(West, "good")}"));
}
