using LotrTactics.Core.Incidents;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// An incident names who can meet it, a company or an army, and an army's incident can adjust it (design §4.1). Wrong
/// ones are rejected with where they are.
/// </summary>
public class ArmyIncidentFileTests
{
    private static string File =>
        IncidentScenario.File(
            ("ashford", $"{ArmyIncidentScenario.Incident("drums", "army", ArmyIncidentScenario.AdjustArmy(-0.05, 5))}, {ArmyIncidentScenario.Incident("rain", "company", IncidentScenario.AdjustPool("hope", -5))}"),
            ("dunmere", ArmyIncidentScenario.Incident("mist", null)));

    private static Scenario Load(string file) => ArmyIncidentScenario.Load(ArmyScenario.Json(), file);

    [Fact]
    public void AnIncidentsSubjectAndItsAdjustArmyLoad()
    {
        var incidents = Load(File).Incidents.Incidents;

        Assert.Equal([new StandsAt("ashford"), new MetBy(SubjectKind.Army)], incidents[0].Filters);
        Assert.Equal([new AdjustArmyBy(-0.05, 5)], incidents[0].Effects);
        Assert.Equal([new StandsAt("ashford"), new MetBy(SubjectKind.Company)], incidents[1].Filters);
        Assert.Equal([new StandsAt("dunmere")], incidents[2].Filters);
    }

    [Fact]
    public void AnAdjustArmyMayLeaveStrengthOrMoraleOut()
    {
        string file = File.Replace("\"strengthBy\": -0.05, ", "", StringComparison.Ordinal);

        Assert.Equal([new AdjustArmyBy(0, 5)], Load(file).Incidents.Incidents[0].Effects);
    }

    [Theory]
    [InlineData("\"subject\": \"army\"", "\"subject\": \"horse\"", "places.ashford[0].subject must be \"company\", \"army\" or \"either\", but is 'horse'.")]
    [InlineData("\"strengthBy\": -0.05", "\"strengthBy\": -0.15", "places.ashford[0].effects[0].strengthBy must be a fraction from -0.1 to 0.1 other than 0, but is -0.15.")]
    [InlineData("\"strengthBy\": -0.05", "\"strengthBy\": 0.2", "places.ashford[0].effects[0].strengthBy must be a fraction from -0.1 to 0.1 other than 0, but is 0.2.")]
    [InlineData("\"strengthBy\": -0.05", "\"strengthBy\": 0", "places.ashford[0].effects[0].strengthBy must be a fraction from -0.1 to 0.1 other than 0, but is 0.")]
    [InlineData("\"moraleBy\": 5", "\"moraleBy\": 0", "places.ashford[0].effects[0].moraleBy must be a number other than 0, but is 0.")]
    [InlineData("\"strengthBy\": -0.05, \"moraleBy\": 5", "\"by\": 5", "places.ashford[0].effects[0] is not valid: ")]
    [InlineData(
        "\"subject\": \"army\"",
        "\"subject\": \"company\"",
        "places.ashford[0].subject must be \"army\" for its effects[0], which acts only on an army, but is 'company'.")]
    [InlineData(
        "\"subject\": \"army\",",
        "",
        "places.ashford[0].subject must be \"army\" for its effects[0], which acts only on an army, but is left out.")]
    [InlineData(
        "\"subject\": \"company\"",
        "\"subject\": \"army\"",
        "places.ashford[1].subject must be \"company\" for its effects[0], which acts only on a company, but is 'army'.")]
    public void AWrongArmyIncidentIsRejectedWithWhereItIs(string valid, string invalid, string expected)
    {
        string file = File.Replace(valid, invalid, StringComparison.Ordinal);
        Assert.NotEqual(File, file);

        var e = Assert.Throws<ScenarioException>(() => Load(file));

        Assert.Contains("incidents.json' is not valid: " + expected, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAdjustArmyNeedsStrengthOrMorale()
    {
        string file = File.Replace(", \"strengthBy\": -0.05, \"moraleBy\": 5", "", StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(file));

        Assert.EndsWith("is not valid: places.ashford[0].effects[0] needs a \"strengthBy\", a \"moraleBy\" or both.", e.Message, StringComparison.Ordinal);
    }
}
