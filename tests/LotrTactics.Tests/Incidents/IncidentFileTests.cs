using LotrTactics.Core.Characters;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// A scenario's incidents are data (design §4.1, ADR-0005): the scenario's incidents section names the incidents file
/// and sets the daily chance, the file lists each place's incidents, and wrong ones are rejected with where they are.
/// </summary>
public class IncidentFileTests
{
    private static string Incident =>
        IncidentScenario.Incident(
            "letter", $"{IncidentScenario.AdjustPool("hope", 5)}, {IncidentScenario.AdjustPool("will", -2.5, who: "one")}",
            template: "{date}: {character} of {subject} gets a letter at {place}.",
            weight: "2");

    private static string File => IncidentScenario.File(("dunmere", IncidentScenario.Incident("mist")), ("ashford", Incident));

    [Fact]
    public void TheIncidentsLoadInTheMapsPlaceOrderWithTheirWeightsEffectsAndTemplates()
    {
        var rules = IncidentScenario.Load(IncidentScenario.Json(dailyChance: "0.15"), File).Incidents;

        Assert.Equal(0.15, rules.DailyChance);
        Assert.Equal(["letter", "mist"], rules.Incidents.Select(i => i.Id));
        var letter = rules.Incidents[0];
        Assert.Equal(("the letter", "ashford", 2.0), (letter.Name, letter.Place, letter.Weight));
        Assert.Equal([new StandsAt("ashford")], letter.Filters);
        Assert.Equal(
            [new AdjustCompanyPool(Pool.Hope, 5, IncidentMembers.All), new AdjustCompanyPool(Pool.Will, -2.5, IncidentMembers.One)],
            letter.Effects);
        Assert.Equal("incident", letter.Template.Kind);
        Assert.Equal(1, rules.Incidents[1].Weight);
    }

    [Fact]
    public void AScenarioWithoutAnIncidentsSectionHasNoIncidents()
    {
        Assert.Equal(IncidentRules.None, Runs.EffectScenario.Load(Runs.EffectScenario.Json()).Incidents);
    }

    [Theory]
    [InlineData("\"ashford\": [", "\"nowhere\": [", "places names 'nowhere', which is not a place on the map 'Test map'.")]
    [InlineData("\"pool\": \"hope\"", "\"pool\": \"courage\"", "places.ashford[0].effects[0].pool must be \"will\" or \"hope\", but is 'courage'.")]
    [InlineData("\"who\": \"one\"", "\"who\": \"some\"", "places.ashford[0].effects[1].who must be \"all\" or \"one\", but is 'some'.")]
    [InlineData("\"by\": 5", "\"by\": 0", "places.ashford[0].effects[0].by must be a number other than 0, but is 0.")]
    [InlineData("\"weight\": 2", "\"weight\": 0", "places.ashford[0].weight must be more than 0, but is 0.")]
    [InlineData("\"id\": \"mist\"", "\"id\": \"letter\"", "places.dunmere[0].id must be present and unique, but is 'letter'.")]
    [InlineData(
        "\"kind\": \"adjustPool\", \"pool\": \"hope\"",
        "\"kind\": \"changeState\", \"character\": \"walker\", \"state\": \"killed\", \"pool\": \"hope\"",
        "places.ashford[0].effects[0].kind must be one of \"adjustPool\", \"adjustArmy\", \"delay\", \"giveAway\", \"learn\", but is 'changeState': an incident only nudges a run.")]
    [InlineData("{subject} gets a letter at {place}", "{subject} gets a letter from {from}", "places.ashford[0].template: ")]
    public void AWrongIncidentIsRejectedWithWhereItIs(string valid, string invalid, string expected)
    {
        string file = File.Replace(valid, invalid, StringComparison.Ordinal);
        Assert.NotEqual(File, file);

        var e = Assert.Throws<ScenarioException>(() => IncidentScenario.Load(IncidentScenario.Json(), file));

        Assert.StartsWith("The incidents file '", e.Message, StringComparison.Ordinal);
        Assert.Contains("incidents.json' is not valid: " + expected, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ATemplateMayNameTheCharacterOnlyWhereAnEffectPicksOne()
    {
        string file = File.Replace("\"who\": \"one\"", "\"who\": \"all\"", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => IncidentScenario.Load(IncidentScenario.Json(), file));

        Assert.Contains("places.ashford[0].template: The template ", e.Message, StringComparison.Ordinal);
        Assert.Contains("uses the slot {character}", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1.5")]
    [InlineData("-0.1")]
    public void ADailyChanceOutside0To1IsRejected(string chance)
    {
        var e = Assert.Throws<ScenarioException>(() => IncidentScenario.Load(IncidentScenario.Json(dailyChance: chance), File));

        Assert.EndsWith($"is not valid: incidents.dailyChance must be from 0 to 1, but is {chance}.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingIncidentsFileIsNamed()
    {
        var e = Assert.Throws<ScenarioException>(() => Runs.EffectScenario.Load(IncidentScenario.Json()));

        Assert.StartsWith("Could not find the incidents file '", e.Message, StringComparison.Ordinal);
    }
}
