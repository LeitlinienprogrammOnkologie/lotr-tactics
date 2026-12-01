using LotrTactics.Core.Incidents;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// An incident's delay, giveAway and learn are read from the incidents file (design §4.1), and wrong ones are rejected
/// with where they are.
/// </summary>
public class IncidentNewsFileTests
{
    private static string File =>
        IncidentScenario.File(("ashford", IncidentScenario.Incident("rumour", $"{LightEffects.Delay(0.5)}, {LightEffects.GiveAway}, {LightEffects.Learn(2.5)}")));

    [Fact]
    public void TheEffectsLoadAsWritten()
    {
        var incident = Assert.Single(IncidentScenario.Load(IncidentScenario.Json(), File).Incidents.Incidents);

        Assert.Equal([new Delay(0.5m), new GiveAway(), new Learn(2.5m)], incident.Effects);
    }

    [Theory]
    [InlineData("\"days\": 0.5", "\"days\": 1.5", "places.ashford[0].effects[0].days must be from 0 to 1, but is 1.5.")]
    [InlineData("\"days\": 0.5", "\"days\": -0.5", "places.ashford[0].effects[0].days must be from 0 to 1, but is -0.5.")]
    [InlineData("\"reach\": 2.5", "\"reach\": -1", "places.ashford[0].effects[2].reach must be 0 or more, but is -1.")]
    [InlineData(
        "\"name\": \"the rumour\",",
        "\"name\": \"the rumour\", \"subject\": \"army\",",
        "places.ashford[0].subject must be \"company\" for its effects[1], which acts only on a company, but is 'army'.")]
    public void AWrongEffectIsRejectedWithWhereItIs(string valid, string invalid, string expected)
    {
        string file = File.Replace(valid, invalid, StringComparison.Ordinal);
        Assert.NotEqual(File, file);

        var e = Assert.Throws<ScenarioException>(() => IncidentScenario.Load(IncidentScenario.Json(), file));

        Assert.Contains("incidents.json' is not valid: " + expected, e.Message, StringComparison.Ordinal);
    }
}
