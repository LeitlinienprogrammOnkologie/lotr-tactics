using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>
/// The pull of an item's lure is a goal to acquire it (design §5, §7), and for a character who does not travel with its
/// holder it steers where their company goes: towards where their faction believes the holder is, never where the
/// holder truly is (ADR-0002). The scenarios are <see cref="EncounterScenario"/>s in which both factions are on the good
/// side, so no one falls upon anyone: the walker holds the trinket at Ashford, and the rider, whose will is half spent,
/// waits at Coldwell with no goal of their own and feels its pull from there.
/// </summary>
public class LurePursuitTests
{
    [Fact]
    public void ALuredCharacterAwayFromTheHolderMakesForWhereTheirFactionBelievesTheHolderIs()
    {
        // From the first evening the hunters believe, falsely, that the walker is at Dunmere, so the rider sets out for
        // Dunmere, not for Ashford, where the walker truly is.
        var run = Run.Start(Pursuit(believedAt: "dunmere"), seed: 1);

        run.SimulateTicks(2);

        Assert.Contains("24 September 3018: The riders set out from Coldwell for Dunmere.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ALuredCharacterWhoseFactionDoesNotKnowWhereTheHolderIsStaysWhereTheyAre()
    {
        var run = Run.Start(Pursuit(believedAt: null), seed: 1);

        run.SimulateTicks(3);

        Assert.NotEmpty(run.LureGoalsOf("rider"));
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("The riders set out", StringComparison.Ordinal));
    }

    [Fact]
    public void ACompanionOfTheHolderIsNotDrawnAnywhereByThePull()
    {
        // The friend travels with the walker, so the pull is something to act on by taking the trinket, not by going
        // anywhere: the walkers stay at Ashford, though the hunters' false belief says the walker is at Dunmere.
        string json = WillScenario.WithPools(Json(believedAt: "dunmere"), "friend", "\"will\": 50");
        json = LureScenario.WithGoal(json, "friend", """{ "kind": "reachPlace", "place": "ashford", "weight": 100 }""");
        var run = Run.Start(EncounterScenario.Load(json), seed: 1);

        run.SimulateTicks(3);

        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("The walkers set out", StringComparison.Ordinal));
    }

    private static Scenario Pursuit(string? believedAt) => EncounterScenario.Load(Json(believedAt));

    private static string Json(string? believedAt)
    {
        string json = LureScenario.WithItems(
            EncounterScenario.Json(friend: new Stats(), ridersAt: "coldwell", riderHunts: null, huntersDisposition: 100),
            WillScenario.Item("trinket", holder: "walker", LureScenario.Lure(strength: 4, range: 10)));
        json = WillScenario.WithPools(json, "rider", "\"will\": 50");
        json = HolderBeliefTests.WithHolderBelief(json, EncounterScenario.Hunters, "trinket", "walker");
        if (believedAt is null)
        {
            return json;
        }

        json = ItemScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    \"effectSkipped\": \"{date}: part of {anchor} comes to nothing for {subject}.\",");
        return TestScenario.WithAnchors(
            json,
            $$"""
            {
              "id": "rumour", "name": "the rumour", "probability": 1,
              "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
              "effects": [ { "kind": "plantBelief", "faction": "hunters", "characters": ["walker"], "place": "{{believedAt}}" } ],
              "template": "{date}: a rumour."
            }
            """);
    }
}
