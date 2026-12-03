using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Verdicts;

/// <summary>Adds verdict conditions (design §10) to a test scenario such as a <see cref="Runs.EffectScenario"/>.</summary>
internal static class VerdictScenario
{
    /// <summary>A verdict condition for <paramref name="side"/>, whose entry reads "{date}: {id} decides the war."</summary>
    /// <param name="conditions">Preconditions as an anchor has them, separated by commas.</param>
    public static string Verdict(string id, string side, string conditions) =>
        $$"""{ "id": "{{id}}", "side": "{{side}}", "conditions": [ {{conditions}} ], "template": "{date}: {{id}} decides the war." }""";

    /// <summary><paramref name="json"/> with a "verdicts" list holding <paramref name="verdicts"/>.</summary>
    public static string WithVerdicts(string json, params string[] verdicts) =>
        TestScenario.Replace(json, "\"endConditions\": [", $"\"verdicts\": [ {string.Join(", ", verdicts)} ],\n  \"endConditions\": [");

    /// <summary>A condition that holds from <paramref name="date"/> on.</summary>
    public static string From(string date) => $$"""{ "kind": "dateWindow", "from": "{{date}}" }""";

    /// <summary>The entries of <paramref name="run"/> that record a verdict.</summary>
    public static List<string> Recorded(Run run) => [.. run.Chronicle.Entries.Where(e => e.Kind == "verdict").Select(e => e.Text)];
}
