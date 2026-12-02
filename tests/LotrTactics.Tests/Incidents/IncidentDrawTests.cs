using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// Whether a company meets an incident on a day is drawn against the scenario's daily chance, on the "incidents" stream
/// keyed by the tick and the company (design §4.1, ADR-0004). The scenarios are <see cref="IncidentScenario"/>s: the
/// walkers wait at Ashford, and there are more incidents for those waiting at places than the run has days.
/// </summary>
public class IncidentDrawTests
{
    private static string Ashford =>
        IncidentScenario.Here([.. Enumerable.Range(1, 40).Select(i => IncidentScenario.Incident($"omen-{i}"))]);

    [Fact]
    public void TwoRunsOnTheSameSeedMeetTheSameIncidents()
    {
        var scenario = IncidentScenario.Load(IncidentScenario.Json(dailyChance: "0.5"), Ashford);

        var first = Run.Complete(scenario, seed: 7);
        var second = Run.Complete(scenario, seed: 7);

        Assert.NotEmpty(first.Incidents);
        Assert.Equal(first.Incidents, second.Incidents);
        Assert.Equal(first.Chronicle.ToText(), second.Chronicle.ToText());
    }

    [Fact]
    public void WithADailyChanceOfAHalfACompanyMeetsAnIncidentOnSomeDaysButNotAll()
    {
        var run = Run.Complete(IncidentScenario.Load(IncidentScenario.Json(dailyChance: "0.5"), Ashford), seed: 7);

        int days = run.Tick + 1;
        int met = run.Incidents.Count(i => string.Equals(i.Subject, "walkers", StringComparison.Ordinal));
        Assert.InRange(met, days / 4, days * 3 / 4);
    }

    [Fact]
    public void WithADailyChanceOf0NoIncidentHappens()
    {
        var run = Run.Complete(IncidentScenario.Load(IncidentScenario.Json(dailyChance: "0"), Ashford), seed: 7);

        Assert.Empty(run.Incidents);
    }

    [Fact]
    public void IncidentsShiftNoOtherDraws()
    {
        // The riders hunt the walkers from Coldwell; what they do draws on the other streams, and incidents (without
        // effects) must leave every one of those draws where it was.
        string json = Encounters.EncounterScenario.Json(friend: new(), ridersAt: "coldwell", riderGoes: "ashford");
        var without = Run.Complete(Encounters.EncounterScenario.Load(json), seed: 3);
        var with = Run.Complete(
            IncidentScenario.Load(
                IncidentScenario.Section(json, """{ "file": "incidents.json", "dailyChance": 0.5 }"""),
                IncidentScenario.File(
                    ("ashford", IncidentScenario.Incident("quiet", template: "{date}: quiet.")),
                    ("brookend", IncidentScenario.Incident("calm", template: "{date}: calm.")))),
            seed: 3);

        Assert.NotEmpty(with.Incidents);
        Assert.Equal(
            without.Chronicle.ToText(),
            string.Join("\n", with.Chronicle.ToText().Split('\n').Where(line => !line.EndsWith(": quiet.", StringComparison.Ordinal) && !line.EndsWith(": calm.", StringComparison.Ordinal))));
    }
}
