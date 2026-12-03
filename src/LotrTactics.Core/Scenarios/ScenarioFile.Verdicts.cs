using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Verdicts;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's verdict conditions (design §10, spec "Verdicts"), which a scenario in a folder keeps in its scenario.json.
/// Each day checks them in their order, and the first that holds decides the war. Each one's shape:
/// <code>
/// {
///   "id": "...",                // unique, and no ending's id: no end condition's, and none of the ending rule's own
///   "side": "side-id",          // the side it decides the war for
///   "conditions": [ ... ],      // at least one, and all must hold: each as an anchor's preconditions are, see ScenarioFile.Anchors.cs
///   "template": "{date}: ..."
/// }
/// </code>
/// With at least one, the ending rule gives a verdict too, if it leaves one side standing before any has held. That one
/// has the ending's id, such as <c>west-wins</c>, and no template of its own, since the ending's closing entry tells it.
/// </summary>
public static partial class ScenarioFile
{
    /// <param name="scenario">The rest of the scenario, its ending rule included, which the verdicts refer to.</param>
    private static List<VerdictCondition> Verdicts(IReadOnlyList<VerdictData> data, Scenario scenario)
    {
        var anchors = scenario.Anchors.Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
        var armies = scenario.FieldedArmies.Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
        List<string> endings = [.. scenario.EndingRule.Endings, .. scenario.EndConditions.Select(c => c.Id)];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var verdicts = new List<VerdictCondition>();
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"verdicts[{i}]";
            var verdict = data[i];
            if (UniqueIds.Problem(verdict.Id, where, seen.Add) is { } problem)
            {
                throw new FormatException(problem);
            }

            if (endings.Contains(verdict.Id, StringComparer.Ordinal))
            {
                throw new FormatException($"{where}.id is '{verdict.Id}', which is one of the scenario's endings ({string.Join(", ", endings)}).");
            }

            var side = DeclaredSideNamed(scenario.Sides, verdict.Side, $"{where}.side");
            if (verdict.Conditions.Count == 0)
            {
                throw new FormatException($"{where}.conditions must have at least one condition.");
            }

            var conditions = verdict.Conditions
                .Select((c, n) => Precondition(
                    c,
                    $"{where}.conditions[{n}]",
                    self: null,
                    anchors,
                    scenario.Calendar,
                    [.. scenario.Characters],
                    scenario.Map,
                    [.. scenario.Items],
                    [.. scenario.Factions],
                    scenario.Sides))
                .ToList();
            for (int n = 0; n < conditions.Count; n++)
            {
                CheckArmyNamed(conditions[n], armies, $"{where}.conditions[{n}]");
            }

            verdicts.Add(new VerdictCondition(
                verdict.Id,
                side,
                conditions,
                At($"{where}.template", () => ChronicleTemplate.Parse(verdict.Template, ChronicleSlots.Date).As("verdict"))));
        }

        return verdicts;
    }

    private sealed record VerdictData(string Id, string Side, IReadOnlyList<PreconditionData> Conditions, string Template);
}
