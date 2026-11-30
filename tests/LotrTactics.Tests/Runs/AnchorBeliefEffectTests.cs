using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Decisions;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// An anchor can plant a belief in a faction (design §4, §6), true or false: where characters are, or who holds an item.
/// The faction acts on it as on anything else it believes (ADR-0002). The hunts are <see cref="HuntScenario"/>s on
/// <see cref="HuntScenario.Map"/>: the walker waits at Eastmoor, and the riders, starting at Southmoor, hunt him.
/// </summary>
public class AnchorBeliefEffectTests
{
    private static readonly string[] WayToNorthmoor =
    [
        "The riders set out from Southfield for the Crossroads.",
        "The riders set out from the Crossroads for Northfield.",
        "The riders set out from Northfield for Northmoor.",
    ];

    [Fact]
    public void APlantedFalseBeliefSendsTheHuntersTheWrongWay()
    {
        var scenario = Hunt(Anchor("rumour", """{ "kind": "plantBelief", "faction": "hunters", "characters": ["walker"], "place": "northmoor" }"""));

        foreach (ulong seed in Seeds)
        {
            var run = Run.Start(scenario, seed);
            Step(run, times: 8);

            Assert.Equal(new AtPlace("northmoor"), run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker")?.Position);
            Assert.Equal(new AtPlace("northmoor"), Riders(run).Position);
            Assert.Equal(WayToNorthmoor, RiderDepartures(run).SkipWhile(d => !d.EndsWith("for the Crossroads.", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void ABeliefPlantedWithNoPlaceIsWhereTheCharactersTrulyAre()
    {
        var scenario = Hunt(Anchor("betrayal", """{ "kind": "plantBelief", "faction": "hunters", "characters": ["walker"] }"""));

        foreach (ulong seed in Seeds)
        {
            var run = Run.Start(scenario, seed);
            Step(run, times: 8);

            Assert.Equal(new AtPlace("eastmoor"), Riders(run).Position);
        }
    }

    [Fact]
    public void APlantedBeliefIsKnownOnlyToTheFactionItIsPlantedIn()
    {
        var run = Run.Start(Hunt(Anchor("rumour", """{ "kind": "plantBelief", "faction": "hunters", "characters": ["walker"], "place": "northmoor" }""")), seed: 1);
        run.Step();

        var entry = Assert.Single(run.Chronicle.Entries, e => e.Text.EndsWith("rumour fires.", StringComparison.Ordinal));
        Assert.Equal([HuntScenario.Hunters], entry.KnownTo);
        Assert.Null(run.BeliefsOf(HuntScenario.Travellers).WhereIs("walker"));
    }

    [Fact]
    public void APlantedBeliefAboutWhoHoldsAnItemTurnsAnItemHuntToThatHolder()
    {
        // The hunters believe the walker, at Eastmoor, holds the trinket. The anchor makes them believe the decoy, whom
        // they believe to be at Northmoor, holds it.
        string json = ItemHuntScenario.Json(HuntScenario.Json(walkerAt: "eastmoor", staleAfter: 10), decoyAt: "northmoor");
        var scenario = Load(
            json,
            Anchor(
                "palantir",
                """
                { "kind": "plantBelief", "faction": "hunters", "item": "trinket", "holder": "decoy" },
                { "kind": "plantBelief", "faction": "hunters", "characters": ["decoy"] }
                """));

        foreach (ulong seed in Seeds)
        {
            var run = Run.Start(scenario, seed);
            Step(run, times: 8);

            Assert.Equal("decoy", run.BeliefsOf(HuntScenario.Hunters).WhoHolds("trinket")?.Holder);
            Assert.Equal("walker", run.HolderOf("trinket"));
            Assert.Equal(new AtPlace("northmoor"), Riders(run).Position);
        }
    }

    [Fact]
    public void ABeliefPlantedWithNoHolderIsWhoTrulyHoldsTheItem()
    {
        var run = Run.Start(
            EffectScenario.Load(
                EffectScenario.Json(ItemScenario.Item("map", holder: "friend")),
                EffectScenario.Anchor("spy", """{ "kind": "plantBelief", "faction": "hunters", "item": "map" }""")),
            seed: 1);
        run.Step();

        Assert.Equal("friend", run.BeliefsOf(EncounterScenario.Hunters).WhoHolds("map")?.Holder);
    }

    [Fact]
    public void WhereAKilledCharacterTrulyIsCannotBePlantedSoThatPartIsSkipped()
    {
        var run = Run.Start(
            EffectScenario.Load(
                EffectScenario.Json(),
                EffectScenario.Anchor(
                    "spy",
                    """
                    { "kind": "changeState", "character": "walker", "state": "killed", "byCompanyOf": "rider" },
                    { "kind": "plantBelief", "faction": "hunters", "characters": ["walker", "friend"] }
                    """)),
            seed: 1);
        run.Step();

        var hunters = run.BeliefsOf(EncounterScenario.Hunters);
        Assert.Null(hunters.WhereIs("walker"));
        Assert.Equal(new AtPlace("ashford"), hunters.WhereIs("friend")?.Position);
        Assert.Equal("walker", Assert.Single(run.SkippedEffects).Subject);
    }

    private static IEnumerable<ulong> Seeds => Enumerable.Range(1, 20).Select(s => (ulong)s);

    private static string Anchor(string id, string effects) =>
        $$"""
        {
          "id": "{{id}}",
          "name": "the {{id}}",
          "probability": 1,
          "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
          "effects": [ {{effects}} ],
          "template": "{date}: {{id}} fires."
        }
        """;

    /// <summary>A hunt with the walker at Eastmoor, whose sightings stay fresh for ten days, and <paramref name="anchor"/>.</summary>
    private static Scenario Hunt(string anchor) => Load(HuntScenario.Json(walkerAt: "eastmoor", staleAfter: 10), anchor);

    private static Scenario Load(string json, string anchor) =>
        HuntScenario.Load(TestScenario.WithAnchors(
            ItemScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    \"effectSkipped\": \"{date}: part of {anchor} comes to nothing for {subject}.\","),
            anchor));

    private static Core.Characters.Company Riders(Run run) => run.Companies.Single(c => c.Id == "riders");

    private static List<string> RiderDepartures(Run run) =>
        run.Chronicle.Entries.Select(e => e.Text[(e.Text.IndexOf(": ", StringComparison.Ordinal) + 2)..])
            .Where(t => t.StartsWith("The riders set out", StringComparison.Ordinal))
            .ToList();

    private static void Step(Run run, int times)
    {
        for (int i = 0; i < times; i++)
        {
            run.Step();
        }
    }
}
