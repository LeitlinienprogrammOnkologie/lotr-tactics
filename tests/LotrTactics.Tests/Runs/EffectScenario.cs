using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// A scenario for the effects anchors apply (design §4), on <see cref="TestScenario.TravelMap"/>, built on an
/// <see cref="EncounterScenario"/> where nobody meets anybody: the walkers (the walker and the friend, of the
/// travellers) wait at Ashford, the riders (the rider, of the hunters) at Coldwell, and the guard (the champion, of the
/// travellers) at Dunmere. Nobody has a goal, so nobody moves unless an anchor says so, and the run ends on 30 October
/// 3018. It has every template an anchor's effects can need.
/// </summary>
internal static class EffectScenario
{
    public const string Templates =
        """
        "effectSkipped": "{date}: part of {anchor} comes to nothing for {subject}.",
            "gaveUp": "{date}: {character} gives up.",
            "restored": "{date}: {character} is restored.",
        """ + "\n    " + WillScenario.Templates;

    /// <summary>The scenario, holding <paramref name="items"/> (each an <see cref="ItemScenario.Item"/> or <see cref="WillScenario.Item"/>).</summary>
    public static string Json(params string[] items)
    {
        string json = EncounterScenario.Json(friend: new Stats(), champion: new Stats(), ridersAt: "coldwell", guardAt: "dunmere");
        json = ItemScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    " + Templates);
        return items.Length == 0 ? json : ItemScenario.WithItems(json, items);
    }

    /// <summary>
    /// An anchor that rolls on the first day, unless <paramref name="preconditions"/> say otherwise, and always fires.
    /// Its entry reads "{date}: {id} fires.", and its name is "the" followed by its id.
    /// </summary>
    public static string Anchor(string id, string effects, string preconditions = """{ "kind": "dateWindow", "from": "23 September 3018" }""") =>
        $$"""
        {
          "id": "{{id}}",
          "name": "the {{id}}",
          "probability": 1,
          "preconditions": [ {{preconditions}} ],
          "effects": [ {{effects}} ],
          "template": "{date}: {{id}} fires."
        }
        """;

    public static Scenario Load(string json, params string[] anchors) =>
        TestScenario.Load(TestScenario.WithAnchors(json, anchors), TestScenario.TravelMap);
}
