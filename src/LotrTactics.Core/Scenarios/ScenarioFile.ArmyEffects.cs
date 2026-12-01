using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The effects an anchor can have on armies (design §4, spec "Anchors"). Each goes in an anchor's "effects" list:
/// <code>
/// { "kind": "addArmy",
///   "army": { "id": "...", ... } }   // a whole army, written as in "armies"; its id is unique among armies and companies
/// { "kind": "removeArmy",
///   "army": "army-id" }              // an army of the scenario's, or one an anchor adds
/// { "kind": "adjustArmy",
///   "army": "army-id",               // as for "removeArmy"
///   "strengthBy": -200,              // optional, a whole number other than 0; strength stays 0 or more
///   "moraleBy": 10 }                 // optional, a number other than 0; morale stays from 0 to 100; one of the two is needed
/// { "kind": "rewriteArmyGoals",
///   "army": "army-id",               // as for "removeArmy"
///   "goals": [ ... ] }               // in place of all its goals, as an army's "goals" are written; may be empty
/// </code>
/// An effect on an army that is not in the run when its anchor fires is skipped, and the chronicle notes it. The
/// templates the effects need:
/// <code>
/// "templates": {
///   "armyAppears": "{date}: {army} ... {place}.",  // needed once an anchor can add an army
///   "armyRemoved": "{date}: {army} ..."            // needed once an anchor can remove an army
/// }
/// </code>
/// A scenario where an anchor can add an army also needs the templates every army needs (see ScenarioFile.Armies.cs).
/// </summary>
public static partial class ScenarioFile
{
    private static AddArmy AddArmyOf(AddArmyData data, string where, List<Character> characters, Map map, List<Faction> factions) =>
        new(ArmyOf(data.Army, $"{where}.army", [.. factions.Select(f => f.Id)], [.. characters.Select(c => c.Id)], map));

    private static RewriteArmyGoals RewriteArmyGoalsOf(RewriteArmyGoalsData data, string where, List<Character> characters, Map map)
    {
        List<string> ids = [.. characters.Select(c => c.Id)];
        return new RewriteArmyGoals(data.Army, [.. data.Goals.Select((goal, g) => ToArmyGoal(goal, $"{where}.goals[{g}]", data.Army, ids, map))]);
    }

    private static AdjustArmy AdjustArmyOf(AdjustArmyData data, string where)
    {
        if (data.StrengthBy is null && data.MoraleBy is null)
        {
            throw new FormatException($"{where} needs a \"strengthBy\", a \"moraleBy\" or both.");
        }

        return new AdjustArmy(
            data.Army,
            data.StrengthBy is not 0 ? data.StrengthBy ?? 0 : throw new FormatException($"{where}.strengthBy must be a whole number other than 0, but is 0."),
            data.MoraleBy is not { } by || (double.IsFinite(by) && by != 0)
                ? data.MoraleBy ?? 0
                : throw new FormatException($"{where}.moraleBy must be a number other than 0, but is {data.MoraleBy}."));
    }

    /// <summary>Whether an anchor can add an army.</summary>
    private static bool AddsArmies(List<Anchor> anchors) => anchors.Any(a => a.Effects.OfType<AddArmy>().Any());

    /// <summary>
    /// Checks the anchors' effects on armies against the scenario's armies and companies, which are read after the
    /// anchors: an army an anchor adds has an id no army or company has, and an army an effect removes or adjusts is one
    /// the scenario or an anchor fields.
    /// </summary>
    private static void CheckArmyEffects(List<Anchor> anchors, List<Army> armies, IEnumerable<string> companies)
    {
        var seen = new HashSet<string>([.. companies, .. armies.Select(a => a.Id)], StringComparer.Ordinal);
        var effects = EffectsOf(anchors);
        foreach (var (effect, where) in effects)
        {
            if (effect is AddArmy add && UniqueIds.Problem(add.Army.Id, $"{where}.army", seen.Add) is { } problem)
            {
                throw new FormatException(problem);
            }
        }

        var fielded = new HashSet<string>(Scenario.Fielded(armies, anchors).Select(a => a.Id), StringComparer.Ordinal);
        foreach (var (effect, where) in effects)
        {
            if (effect is ArmyEffect { Army: var army } && !fielded.Contains(army))
            {
                throw new FormatException($"{where}.army names '{army}', which is not one of the scenario's armies.");
            }
        }
    }

    /// <summary>Reads the templates the anchors' effects on armies need.</summary>
    private static ScenarioTemplates WithArmyEffectTemplates(ScenarioTemplates templates, TemplatesData data, List<Anchor> anchors)
    {
        var effects = EffectsOf(anchors);
        return templates with
        {
            ArmyAppears = NeededTemplate("armyAppears", data.ArmyAppears, NeededBy<AddArmy>(), ChronicleSlots.Date, ChronicleSlots.Army, ChronicleSlots.Place),
            ArmyRemoved = NeededTemplate("armyRemoved", data.ArmyRemoved, NeededBy<RemoveArmy>(), ChronicleSlots.Date, ChronicleSlots.Army),
        };

        string? NeededBy<T>() => effects.Where(e => e.Effect is T).Select(e => e.Where).FirstOrDefault();
    }

    private sealed record AddArmyData(ArmyData Army) : EffectData;

    private sealed record RemoveArmyData(string Army) : EffectData;

    private sealed record AdjustArmyData(string Army, int? StrengthBy = null, double? MoraleBy = null) : EffectData;

    private sealed record RewriteArmyGoalsData(string Army, IReadOnlyList<GoalData> Goals) : EffectData;
}
