using System.Text.Json.Nodes;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// The incidents written for the two maps, data/incidents/road-to-rivendell.json and data/incidents/westfold.json
/// (design §4.1, spec "Content"). Each is read with the milestone scenario on its map, given an incidents section that
/// names the file whether or not the scenario has one yet. Every place needs at least three place incidents that some
/// company or army of that scenario could meet. That is checked here rather than by the loader, so that a test scenario
/// can give one place a single incident.
/// </summary>
public class IncidentContentTests
{
    public static TheoryData<string, string> Maps => new()
    {
        { "road-to-rivendell.json", "road-to-rivendell.json" },
        { "helms-deep.json", "westfold.json" },
    };

    [Theory]
    [MemberData(nameof(Maps))]
    public void EveryPlaceOnTheMapHasAtLeastThreePlaceIncidentsSomeoneInTheScenarioCouldMeet(string scenarioFile, string incidentsFile)
    {
        var scenario = Load(scenarioFile, incidentsFile);
        var subjects = SubjectsOf(scenario);

        Assert.All(scenario.Map.Places, place =>
        {
            var here = subjects.Select(s => s with { Position = new AtPlace(place.Id) }).ToList();
            int count = scenario.Incidents.Incidents.Count(i =>
                string.Equals(i.Place, place.Id, StringComparison.Ordinal) && here.Exists(s => i.Fits(s, scenario.Map)));
            Assert.True(count >= 3, $"{place.Id} has {count} place incidents someone could meet.");
        });
    }

    [Theory]
    [MemberData(nameof(Maps))]
    public void TheFileHasItsShareOfTheFifteenOrSoCommonIncidents(string scenarioFile, string incidentsFile)
    {
        var scenario = Load(scenarioFile, incidentsFile);

        Assert.InRange(scenario.Incidents.Incidents.Count(i => i.Place is null), 5, 12);
    }

    [Theory]
    [MemberData(nameof(Maps))]
    public void EveryTemplateFillsFromTheSlotsWhereItsIncidentCanHappen(string scenarioFile, string incidentsFile)
    {
        var scenario = Load(scenarioFile, incidentsFile);

        Assert.All(scenario.Incidents.Incidents, incident =>
        {
            string text = incident.Template.Render(
                (ChronicleSlots.Date, "1 March"),
                (ChronicleSlots.Subject, "The walkers"),
                (ChronicleSlots.Place, "Ashford"),
                (ChronicleSlots.From, "Ashford"),
                (ChronicleSlots.To, "Brookend"),
                (ChronicleSlots.Character, "the walker"));
            Assert.StartsWith("1 March: ", text, StringComparison.Ordinal);
            if (incident.Effects.Any(e => e.PicksAMember))
            {
                // The member alone, since a company of one would otherwise be named twice.
                Assert.Contains("the walker", text, StringComparison.Ordinal);
                Assert.DoesNotContain("The walkers", text, StringComparison.Ordinal);
            }
            else
            {
                Assert.Contains("The walkers", text, StringComparison.Ordinal);
            }

            Assert.EndsWith(".", text, StringComparison.Ordinal);
            Assert.Equal("incident", incident.Template.Kind);
        });
    }

    [Theory]
    [MemberData(nameof(Maps))]
    public void RunsMeetingAnIncidentEveryDayWriteEveryEntryInFull(string scenarioFile, string incidentsFile)
    {
        var scenario = Load(scenarioFile, incidentsFile);

        var met = new HashSet<string>(StringComparer.Ordinal);
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(scenario, seed);
            var entries = run.Chronicle.Entries.Where(e => e.Kind == "incident").ToList();
            Assert.Equal(run.Incidents.Count, entries.Count);
            Assert.All(entries, e => Assert.DoesNotContain('{', e.Text));
            met.UnionWith(run.Incidents.Select(i => i.Incident));
        }

        Assert.NotEmpty(met);
    }

    [Fact]
    public void TheWestfoldHasPlaceIncidentsForArmiesAtEveryPlaceTheyStartOrFight()
    {
        var scenario = Load("helms-deep.json", "westfold.json");

        Assert.All(
            new[] { "isengard", "fords-of-isen", "edoras", "westfold", "helms-dike", "hornburg" },
            place => Assert.Contains(scenario.Incidents.Incidents, i =>
                string.Equals(i.Place, place, StringComparison.Ordinal) && i.Filters.Contains(new MetBy(SubjectKind.Army))));
    }

    /// <summary>
    /// The milestone scenario <paramref name="scenarioFile"/>, with an incidents section naming
    /// <paramref name="incidentsFile"/>, a daily chance of 1 and no cooldown.
    /// </summary>
    internal static Scenario Load(string scenarioFile, string incidentsFile)
    {
        string path = RepoPaths.At("data", "scenarios", scenarioFile);
        var json = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        json["incidents"] = new JsonObject
        {
            ["file"] = $"../incidents/{incidentsFile}",
            ["dailyChance"] = 1,
            ["cooldown"] = 0,
        };
        string text = json.ToJsonString();

        return ScenarioFile.Parse(path, p => string.Equals(p, path, StringComparison.Ordinal) ? text : File.Exists(p) ? File.ReadAllText(p) : null);
    }

    /// <summary>
    /// A subject for every company the scenario starts with, on the starting sides of its members' factions, and every army it
    /// fields or an anchor can bring in, on its faction's starting side. Where they stand is left for the caller to set.
    /// </summary>
    private static List<IncidentSubject> SubjectsOf(Scenario scenario)
    {
        var nowhere = new AtPlace("");
        var companies = scenario.Companies.Select(c => new IncidentSubject(c.Id, c.Name, nowhere, [])
        {
            Sides = [.. c.Members.Select(scenario.FactionOf).OfType<string>().Select(f => scenario.Faction(f).StartingSide).Distinct()],
        });
        var armies = scenario.FieldedArmies.Select(a => new IncidentSubject(a.Id, a.Name, nowhere, [a.Faction])
        {
            Kind = SubjectKind.Army,
            Sides = [scenario.Faction(a.Faction).StartingSide],
        });

        return [.. companies, .. armies];
    }
}
