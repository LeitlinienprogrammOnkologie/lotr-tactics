using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Beliefs;

/// <summary>
/// Which of the sightings detection makes the chronicle writes (design §9, §11, §16; ticket 32). Two scenario settings in
/// "detection" decide it: after how many days unseen a company that hasn't moved is news again, and whether the chronicle
/// writes sightings of every company or only of those hostile to the faction that saw them. Every sighting still renews
/// its faction's beliefs, whatever they say.
/// </summary>
/// <remarks>
/// The riders and the walkers stand together at Ashford (<see cref="EncounterScenario"/>), and the rider hunts no one, so
/// they only see each other. The riders are on the evil side and the walkers on the good, unless a test says otherwise.
/// </remarks>
public class SightingsInTheChronicleTests
{
    private const string RidersSpotTheWalkers = "The riders spot The walkers at Ashford.";

    private const string Wanderers = "wanderers";

    /// <summary>
    /// With even ratings, the riders see the walkers on about half the days. A sighting is written only when the riders had
    /// gone the scenario's days without one, or had never seen them: one day if the scenario leaves it out, as before.
    /// </summary>
    [Theory]
    [InlineData(null, 1)]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    public void ACompanyThatHasNotMovedIsNewsAgainOnlyAfterTheScenariosDaysUnseen(int? newsAgainAfterDays, int daysUnseen)
    {
        var scenario = Load(newsAgainAfterDays is null ? null : $$"""{ "reach": 0, "newsAgainAfterDays": {{newsAgainAfterDays}} }""");
        int quietened = 0, writtenAgain = 0;

        for (ulong seed = 1; seed <= 5; seed++)
        {
            var run = Run.Start(scenario, seed);
            var seenOn = new List<int>();
            for (int tick = 0; tick < 20; tick++)
            {
                run.SimulateTick();
                if (run.BeliefsOf(EncounterScenario.Hunters).WhereIsCompany("walkers")?.Tick == tick)
                {
                    seenOn.Add(tick);
                }
            }

            var news = seenOn.Where(tick => !seenOn.Any(seen => seen < tick && seen >= tick - daysUnseen)).ToList();
            Assert.Equal(news, WrittenOn(run, RidersSpotTheWalkers));
            quietened += seenOn.Count - news.Count;
            writtenAgain += news.Count - 1;
        }

        Assert.True(writtenAgain > 0 && (daysUnseen == 0 || quietened > 0), $"{quietened} sightings were quietened and {writtenAgain} written again.");
    }

    /// <summary>
    /// The riders walk beside the walkers to Brookend, a day and a half away, and they all stay there. The sharp-eyed riders
    /// see the walkers every day, and a week unseen never comes, but the walkers somewhere new are news at once.
    /// </summary>
    [Fact]
    public void ACompanySeenSomewhereNewIsNewsWhateverTheDays()
    {
        var run = Run.Start(
            EncounterScenario.Load(EncounterScenario.Json(
                walker: new Stats(Stealth: 1),
                walkerGoes: "brookend",
                rider: new Stats(Perception: 10),
                riderGoes: "brookend",
                riderHunts: null,
                detection: """{ "reach": 0, "newsAgainAfterDays": 7 }""")),
            seed: 1);

        run.SimulateTicks(20);

        Assert.Equal(19, run.BeliefsOf(EncounterScenario.Hunters).WhereIsCompany("walkers")?.Tick);
        Assert.Equal(
            [
                "23 September 3018: The riders spot The walkers between Ashford and Brookend.",
                "24 September 3018: The riders spot The walkers at Brookend.",
            ],
            run.Chronicle.Entries.Select(e => e.Text).Where(t => t.Contains("The riders spot", StringComparison.Ordinal)));
    }

    /// <summary>
    /// The sharp-eyed riders and walkers see each other on the first day. Left out, or with "all", the chronicle writes
    /// both sightings, whatever sides they are on. With "hostile", it writes them only while the riders are on the side
    /// hostile to the walkers', not when they are on the same side or neutral. Every sighting still sets the beliefs.
    /// </summary>
    [Theory]
    [InlineData(null, 100, true)]
    [InlineData("all", 100, true)]
    [InlineData("hostile", -100, true)]
    [InlineData("hostile", 100, false)]
    [InlineData("hostile", 0, false)]
    public void WithHostileOnlyTheChronicleWritesOnlySightingsOfCompaniesHostileToTheFactionThatMadeThem(
        string? chronicled, int huntersDisposition, bool written)
    {
        var run = Run.Start(
            Load(chronicled is null ? null : $$"""{ "reach": 0, "chronicled": "{{chronicled}}" }""", huntersDisposition, sharpEyed: true),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(0, run.BeliefsOf(EncounterScenario.Hunters).WhereIsCompany("walkers")?.Tick);
        Assert.Equal(0, run.BeliefsOf(EncounterScenario.Travellers).WhereIsCompany("riders")?.Tick);
        Assert.Equal(
            written ? ["23 September 3018: The walkers spot The riders at Ashford.", "23 September 3018: " + RidersSpotTheWalkers] : [],
            run.Chronicle.Entries.Select(e => e.Text).Where(t => t.Contains(" spot ", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A wanderer, whose faction is on no side, rides with the rider, so the riders' sighting of the walkers goes to both
    /// their factions. Only the hunters are hostile to the walkers, so with "hostile" the entry is known to them alone,
    /// though the wanderers still learn where the walkers are.
    /// </summary>
    [Theory]
    [InlineData(null, new[] { EncounterScenario.Hunters, Wanderers })]
    [InlineData("hostile", new[] { EncounterScenario.Hunters })]
    public void WithHostileOnlyTheEntryIsKnownOnlyToTheFactionsTheCompanyIsHostileTo(string? chronicled, string[] knownTo)
    {
        string json = EncounterScenario.Json(
            walker: new Stats(Stealth: 1),
            rider: new Stats(Perception: 10),
            riderHunts: null,
            detection: chronicled is null ? null : $$"""{ "reach": 0, "chronicled": "{{chronicled}}" }""");
        json = TestScenario.Replace(json, "\"members\": [\"rider\"] }", "\"members\": [\"rider\"] }, { \"id\": \"wanderers\", \"name\": \"The wanderers\", \"members\": [\"wanderer\"] }");
        json = TestScenario.Replace(json, "{ \"id\": \"rider\", \"name\": \"The rider\",", "{ \"id\": \"wanderer\", \"name\": \"The wanderer\" }, { \"id\": \"rider\", \"name\": \"The rider\",");
        json = TestScenario.Replace(json, "\"members\": [\"rider\"], \"at\"", "\"members\": [\"rider\", \"wanderer\"], \"at\"");
        var run = Run.Start(EncounterScenario.Load(json), seed: 1);

        run.SimulateTick();

        Assert.Equal(0, run.BeliefsOf(Wanderers).WhereIsCompany("walkers")?.Tick);
        Assert.Equal(knownTo, Assert.Single(run.Chronicle.Entries, e => e.Text.EndsWith(RidersSpotTheWalkers, StringComparison.Ordinal)).KnownTo);
    }

    [Theory]
    [InlineData("""{ "reach": 0, "newsAgainAfterDays": -1 }""", "detection.newsAgainAfterDays must be 0 or more, but is -1.")]
    [InlineData("""{ "reach": 0, "chronicled": "friends" }""", "detection.chronicled must be \"all\" or \"hostile\", but is \"friends\".")]
    [InlineData("""{ "reach": 0, "chronicled": "Hostile" }""", "detection.chronicled must be \"all\" or \"hostile\", but is \"Hostile\".")]
    [InlineData("""{ "newsAgainAfterDays": 7 }""", "missing required properties including: 'reach'")]
    public void AnInvalidSettingIsRejectedWithItsField(string detection, string error)
    {
        var problem = Assert.Throws<ScenarioException>(() => Load(detection));

        Assert.Contains(error, problem.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The walkers and the riders at Ashford with <paramref name="detection"/>, even ratings, or, if
    /// <paramref name="sharpEyed"/>, each seeing the other at a chance of 0.989.
    /// </summary>
    private static Scenario Load(string? detection, int huntersDisposition = -100, bool sharpEyed = false)
    {
        var stats = sharpEyed ? new Stats(Stealth: 1, Perception: 10) : new Stats();
        return EncounterScenario.Load(EncounterScenario.Json(
            walker: stats, rider: stats, riderHunts: null, huntersDisposition: huntersDisposition, detection: detection));
    }

    /// <summary>The ticks of the entries of <paramref name="run"/>'s chronicle that end with <paramref name="text"/>.</summary>
    private static List<int> WrittenOn(Run run, string text) =>
        [.. run.Chronicle.Entries.Where(e => e.Text.EndsWith(text, StringComparison.Ordinal)).Select(e => e.Tick)];
}
