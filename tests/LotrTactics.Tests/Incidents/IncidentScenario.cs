using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// A scenario for incidents (design §4.1), built on an <see cref="EffectScenario"/> where nobody moves: the walkers (the
/// walker and the friend, of the travellers) wait at Ashford, the riders (the rider, of the hunters) at Coldwell, and the
/// guard (the champion, of the travellers) at Dunmere. Its incidents section names incidents.json, written beside it.
/// </summary>
internal static class IncidentScenario
{
    /// <summary>The scenario, meeting an incident on each day with <paramref name="dailyChance"/> (a JSON number).</summary>
    public static string Json(string dailyChance = "1") =>
        Section(EffectScenario.Json(), $$"""{ "file": "incidents.json", "dailyChance": {{dailyChance}} }""");

    /// <summary>Gives <paramref name="json"/> the incidents section <paramref name="section"/>.</summary>
    public static string Section(string json, string section) =>
        json.Replace("\"endConditions\": [", $"\"incidents\": {section},\n  \"endConditions\": [", StringComparison.Ordinal);

    /// <summary>An incidents file whose places each list the incidents given for them (JSON objects, comma-separated).</summary>
    public static string File(params (string Place, string Incidents)[] places) =>
        $$"""
        {
          "places": {
            {{string.Join(",\n    ", places.Select(p => $"\"{p.Place}\": [ {p.Incidents} ]"))}}
          }
        }
        """;

    /// <summary>
    /// An incidents file with the common incidents <paramref name="common"/> (JSON objects, comma-separated), and places
    /// that each list the incidents given for them.
    /// </summary>
    public static string FileWithCommon(string common, params (string Place, string Incidents)[] places) =>
        $$"""
        {
          "common": [ {{common}} ],
          "places": {
            {{string.Join(",\n    ", places.Select(p => $"\"{p.Place}\": [ {p.Incidents} ]"))}}
          }
        }
        """;

    /// <summary>
    /// An incidents file whose only incidents are <paramref name="incidents"/> (each an <see cref="Incident"/>), as common
    /// incidents for subjects at a place. A company or army waiting at a place meets them there, as it never meets that
    /// place's own incidents (design §4.1): what tests of an incident's effects use. Each subject meets each at most once.
    /// </summary>
    public static string Here(params string[] incidents) =>
        FileWithCommon(string.Join(", ", incidents.Select(i => With(i, "\"where\": \"place\""))));

    /// <summary>The incident <paramref name="incident"/> (an <see cref="Incident"/>) with the filters <paramref name="filters"/>, such as <c>"side": "good"</c>.</summary>
    public static string With(string incident, string filters) => incident.Insert(incident.IndexOf('{', StringComparison.Ordinal) + 1, $" {filters},");

    /// <summary>An incident with <paramref name="effects"/> (JSON objects, comma-separated). Its name is "the" and its id.</summary>
    public static string Incident(
        string id, string effects = "", string template = "{date}: {subject} meet the {id} at {place}.", string weight = "") =>
        $$"""
        {
          "id": "{{id}}",
          "name": "the {{id}}",
          {{(weight.Length == 0 ? "" : $"\"weight\": {weight},")}}
          "effects": [ {{effects}} ],
          "template": "{{template.Replace("{id}", id, StringComparison.Ordinal)}}"
        }
        """;

    /// <summary>An adjustPool effect on <paramref name="who"/> ("all" or "one") of the members.</summary>
    public static string AdjustPool(string pool, double by, string who = "all") =>
        FormattableString.Invariant($$"""{ "kind": "adjustPool", "pool": "{{pool}}", "by": {{by}}, "who": "{{who}}" }""");

    /// <summary>Loads <paramref name="json"/> on the test travel map, with <paramref name="incidents"/> as incidents.json.</summary>
    public static Scenario Load(string json, string incidents) =>
        TestScenario.LoadWithFiles(json, TestScenario.TravelMap, ("incidents.json", incidents));
}
