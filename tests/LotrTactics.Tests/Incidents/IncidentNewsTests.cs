using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Decisions;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// An incident can give a company away to the other side, or tell its subject where the nearest hostile company or army
/// is (design §4.1). The other side believes what it is told, and acts on it as on anything else it believes (ADR-0002).
/// The hunts are <see cref="HuntScenario"/>s on <see cref="HuntScenario.Map"/>, with the travellers good and the hunters
/// evil: the walker waits at Eastmoor, and the riders, starting at Southmoor, hunt him.
/// </summary>
public class IncidentNewsTests
{
    [Fact]
    public void AGiveAwayTellsTheOtherSideWhereTheCompanyIsAndTheHuntersComeForIt()
    {
        var scenario = Hunt(LightEffects.GiveAway);

        foreach (ulong seed in Seeds)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            var belief = run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker");
            Assert.Equal((new AtPlace("eastmoor"), 0), (belief?.Position, belief?.Tick));
            var entry = Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal));
            Assert.Equal([HuntScenario.Travellers, HuntScenario.Hunters], entry.KnownTo);

            run.SimulateTicks(7);

            Assert.Equal(new AtPlace("eastmoor"), Riders(run).Position);
        }
    }

    [Fact]
    public void WithoutAGiveAwayTheHuntersDoNotKnowWhereTheCompanyIs()
    {
        var scenario = Hunt(IncidentScenario.AdjustPool("hope", -1));

        foreach (ulong seed in Seeds)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            Assert.Null(run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker"));
            Assert.Equal([HuntScenario.Travellers], Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)).KnownTo);

            run.SimulateTicks(7);

            Assert.NotEqual(new AtPlace("eastmoor"), Riders(run).Position);
        }
    }

    private static IEnumerable<ulong> Seeds => Enumerable.Range(1, 10).Select(s => (ulong)s);

    /// <summary>
    /// A hunt with the walker at Eastmoor, whose sightings stay fresh for ten days, the travellers good and the hunters
    /// evil, and Eastmoor's one incident with <paramref name="effects"/>.
    /// </summary>
    private static Scenario Hunt(string effects)
    {
        string json = HuntScenario.Json(walkerAt: "eastmoor", staleAfter: 10);
        json = ItemScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    " + EncounterTemplates);
        json = ItemScenario.Replace(json, "\"name\": \"The travellers\",", "\"name\": \"The travellers\", \"disposition\": 100,");
        json = ItemScenario.Replace(json, "\"name\": \"The hunters\",", "\"name\": \"The hunters\", \"disposition\": -100,");
        return TestScenario.Load(
            IncidentScenario.Section(json, """{ "file": "incidents.json", "dailyChance": 1 }"""),
            HuntScenario.Map,
            ("incidents.json", IncidentScenario.File(("eastmoor", IncidentScenario.Incident("spy", effects)))));
    }

    /// <summary>The templates a scenario with characters on sides needs, for when the riders fall upon the walker.</summary>
    private const string EncounterTemplates =
        """
        "encounterAtPlace": "{date}: {searcher} fall upon {company} at {place}.",
            "encounterOnRoute": "{date}: {searcher} fall upon {company} between {from} and {to}.",
            "subdued": "{date}: {character} is taken by {company}.",
            "killed": "{date}: {character} is killed by {company}.",
            "escape": "{date}: {character} gets away from {company}.",
        """;

    private static Core.Characters.Company Riders(Run run) => run.Companies.Single(c => c.Id == "riders");
}
