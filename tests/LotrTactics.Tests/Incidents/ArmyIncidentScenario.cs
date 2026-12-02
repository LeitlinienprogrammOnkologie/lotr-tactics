using System.Globalization;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// Builds <see cref="ArmyScenario"/>s with incidents (design §4.1): the west (good) and the east (evil) field armies on
/// the test travel map, and each day brings an incident to every company and army that has one to meet.
/// </summary>
internal static class ArmyIncidentScenario
{
    /// <summary><paramref name="json"/>, an army scenario, meeting an incident from incidents.json on each day.</summary>
    public static string WithIncidents(string json) =>
        IncidentScenario.Section(json, """{ "file": "incidents.json", "dailyChance": 1 }""");

    /// <summary>
    /// An incident with <paramref name="effects"/> (JSON objects, comma-separated) that <paramref name="subject"/>
    /// ("company", "army" or null for either) can meet. Its name is "the" and its id.
    /// </summary>
    public static string Incident(string id, string? subject, string effects = "") =>
        $$"""
        {
          "id": "{{id}}",
          "name": "the {{id}}",
          {{(subject is null ? "" : $"\"subject\": \"{subject}\",")}}
          "effects": [ {{effects}} ],
          "template": "{date}: {subject} meet the {{id}} at {place}."
        }
        """;

    /// <summary>An adjustArmy effect, by a fraction of the army's strength and an amount of its morale.</summary>
    public static string AdjustArmy(double strengthBy, double moraleBy) =>
        string.Create(CultureInfo.InvariantCulture, $$"""{ "kind": "adjustArmy", "strengthBy": {{strengthBy}}, "moraleBy": {{moraleBy}} }""");

    /// <summary>Loads <paramref name="json"/> on the test travel map, with <paramref name="incidents"/> as incidents.json.</summary>
    public static Scenario Load(string json, string incidents) => IncidentScenario.Load(WithIncidents(json), incidents);
}
