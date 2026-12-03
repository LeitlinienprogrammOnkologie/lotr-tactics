using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Decisions;
using LotrTactics.Tests.Encounters;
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

    [Fact]
    public void AGiveAwayTellsNoOneOfAnotherSideNotHostileToTheCompanys()
    {
        var run = Run.Start(Hunt(LightEffects.GiveAway, TestSides.AtPeace), seed: 1);
        run.SimulateTick();

        Assert.Null(run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker"));
        Assert.Equal([HuntScenario.Travellers], Assert.Single(run.Chronicle.Entries, e => string.Equals(e.Kind, "incident", StringComparison.Ordinal)).KnownTo);
    }

    [Fact]
    public void ALearnFindsNoOneOfAnotherSideNotHostileToTheSubjects()
    {
        var run = Run.Start(Hunt(LightEffects.Learn(100), TestSides.AtPeace), seed: 1);
        run.SimulateTick();

        Assert.Null(run.BeliefsOf(HuntScenario.Travellers).WhereIsCompany("riders"));
    }

    [Fact]
    public void ALearnTellsTheSubjectsFactionsWhereTheNearestHostileCompanyWithinReachTrulyIs()
    {
        // The walkers at Ashford: the riders at Coldwell are two and a half days away.
        var run = Met(EffectScenario.Json(), "good", LightEffects.Learn(2.5));

        var belief = run.BeliefsOf(EncounterScenario.Travellers).WhereIs("rider");
        Assert.Equal((new AtPlace("coldwell"), 0), (belief?.Position, belief?.Tick));
        Assert.Equal(new AtPlace("coldwell"), run.BeliefsOf(EncounterScenario.Travellers).WhereIsCompany("riders")?.Position);
        Assert.Equal([EncounterScenario.Travellers], Assert.Single(run.Chronicle.Entries, IsIncident).KnownTo);
    }

    [Fact]
    public void ALearnFindsTheNearestOfTheHostileCompanies()
    {
        // The riders at Coldwell: the guard at Dunmere is two days away, the walkers at Ashford two and a half.
        var run = Met(EffectScenario.Json(), "evil", LightEffects.Learn(5));

        var hunters = run.BeliefsOf(EncounterScenario.Hunters);
        Assert.Equal(new AtPlace("dunmere"), hunters.WhereIs("champion")?.Position);
        Assert.Null(hunters.WhereIs("walker"));
    }

    [Fact]
    public void BeyondReachALearnFindsNoOneAndNothingIsNoted()
    {
        var run = Met(EffectScenario.Json(), "good", LightEffects.Learn(2));

        Assert.Null(run.BeliefsOf(EncounterScenario.Travellers).WhereIs("rider"));
        Assert.Equal(["23 September 3018: the run starts.", "23 September 3018: The walkers meet the spy at Ashford."], run.Chronicle.Entries.Select(e => e.Text));
        Assert.Empty(run.SkippedEffects);
    }

    [Theory]
    [InlineData(1, 1.5)]
    [InlineData(2, 2)]
    public void ALearnFindsAHostileArmyWhereItTrulyIsOnItsMarch(int marchPace, double reach)
    {
        // The scouts of the West at Ashford; the raiders of the East march from Coldwell for Ashford. With a march pace of
        // 1, they reach Brookend, a day and a half from Ashford, on the first day; with 2, they are half a travel day out
        // of Coldwell, two days from Ashford.
        string json = ArmyScenario.Json(
            armies: [ArmyScenario.Army("raiders", "east", "coldwell", strength: 700, marchPace: marchPace, goes: "ashford")],
            scouts: new ArmyScenario.Scouts("west", "ashford"));

        var run = Met(json, "good", LightEffects.Learn(reach));

        var raiders = run.Armies.Single(a => a.Id == "raiders");
        var belief = run.BeliefsOf("west").WhereIsArmy("raiders");
        Assert.Equal((raiders.Position, 700, 0), (belief?.Position, belief?.Strength, belief?.Tick));

        var tooFar = Met(json, "good", LightEffects.Learn(reach - 0.1));

        Assert.Null(tooFar.BeliefsOf("west").WhereIsArmy("raiders"));
    }

    [Fact]
    public void AnArmysLearnTellsItsFactionWhereTheNearestHostileCompanyIs()
    {
        // The host of the West at Ashford; the scouts of the East at Coldwell, two and a half days away.
        string json = ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford")], scouts: new ArmyScenario.Scouts("east", "coldwell"));

        var run = Met(json, "good", LightEffects.Learn(2.5));

        Assert.Equal([new Core.Incidents.IncidentMet("spy", 0, "host")], run.Incidents);
        Assert.Equal(new AtPlace("coldwell"), run.BeliefsOf("west").WhereIs("scout")?.Position);
        Assert.Equal(["west"], Assert.Single(run.Chronicle.Entries, IsIncident).KnownTo);
    }

    [Fact]
    public void AnArmyGivesNothingAwayAndNothingIsNoted()
    {
        string json = ArmyScenario.Json(armies: [ArmyScenario.Army("host", "west", "ashford"), ArmyScenario.Army("horde", "east", "coldwell")]);

        var run = Met(json, "good", LightEffects.GiveAway);

        Assert.Null(run.BeliefsOf("east").WhereIsArmy("host"));
        Assert.Equal(["west"], Assert.Single(run.Chronicle.Entries, IsIncident).KnownTo);
    }

    private static bool IsIncident(Core.Chronicles.ChronicleEntry entry) => string.Equals(entry.Kind, "incident", StringComparison.Ordinal);

    /// <summary>
    /// <paramref name="json"/> on <see cref="TestScenario.TravelMap"/>, with one incident, for companies and armies of
    /// <paramref name="side"/> waiting at a place, of <paramref name="effects"/>, after the first day.
    /// </summary>
    private static Run Met(string json, string side, string effects)
    {
        var run = Run.Start(
            IncidentScenario.Load(
                IncidentScenario.Section(json, """{ "file": "incidents.json", "dailyChance": 1 }"""),
                IncidentScenario.Here(IncidentScenario.With(IncidentScenario.Incident("spy", effects), $"\"side\": \"{side}\""))),
            seed: 1);
        run.SimulateTick();
        return run;
    }

    private static IEnumerable<ulong> Seeds => Enumerable.Range(1, 10).Select(s => (ulong)s);

    /// <summary>
    /// A hunt with the walker at Eastmoor, whose sightings stay fresh for ten days, the travellers good and the hunters
    /// evil, and one incident for the good side waiting at a place, with <paramref name="effects"/>.
    /// </summary>
    private static Scenario Hunt(string effects, Func<string, string>? with = null)
    {
        string json = HuntScenario.Json(walkerAt: "eastmoor", staleAfter: 10);
        json = ItemScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    " + EncounterTemplates);
        json = ItemScenario.Replace(json, "\"name\": \"The travellers\",", "\"name\": \"The travellers\", \"disposition\": 100,");
        json = ItemScenario.Replace(json, "\"name\": \"The hunters\",", "\"name\": \"The hunters\", \"disposition\": -100,");
        return TestScenario.LoadWithFiles(
            IncidentScenario.Section(with is null ? json : with(json), """{ "file": "incidents.json", "dailyChance": 1 }"""),
            HuntScenario.Map,
            ("incidents.json", IncidentScenario.Here(IncidentScenario.With(IncidentScenario.Incident("spy", effects), "\"side\": \"good\""))));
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
