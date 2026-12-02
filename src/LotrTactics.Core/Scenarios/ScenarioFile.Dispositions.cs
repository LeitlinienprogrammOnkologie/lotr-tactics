using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Dispositions that move during a run (design §5, spec "Dispositions toward each side"). An anchor's effect can shift a
/// faction's dispositions, and its precondition can be a faction's side:
/// <code>
/// { "kind": "shiftDisposition", "faction": "faction-id",
///   "toward": "side-id",             // or "awayFrom": a side's id, one of the two: the side the faction moves toward,
///                                    // and so away from every side hostile to it, or the other way round
///   "by": 20 }                       // a whole number more than 0
/// { "kind": "onSide", "faction": "faction-id",
///   "side": "side-id" }              // a side's id, or "neutral": the side the faction is on when the anchor is considered
/// </code>
/// A faction marked <c>"fixed": true</c> never moves: a shift on it is skipped, and the chronicle notes it.
/// The templates for a faction changing side, needed once the scenario can move a disposition, as an anchor's shift on a
/// faction that is not fixed can, and so can a goal to sway a faction that has a leader (see ScenarioFile.Envoys.cs), the
/// leader of a faction that is not fixed, who pulls it each day (<see cref="SwayRules.LeaderPull"/>), and harm to the
/// places such a faction cares about (ScenarioFile.Cares.cs):
/// <code>
/// "sides": [ { "id": "...", "name": "...", "templates": {
///   "joins": "{date}: {faction} ..." } } ],        // each side's own: its disposition toward the side reached +60
/// "templates": {
///   "fallsBackToNeutral": "{date}: {faction} ..."   // its disposition toward its side came back inside +30
/// }
/// </code>
/// A side's joins entry has the kind <c>joins:</c> and the side's id, such as <c>joins:west</c>.
/// </summary>
public static partial class ScenarioFile
{
    private static ShiftDisposition ShiftDispositionOf(ShiftDispositionData data, string where, List<Faction> factions, Sides sides)
    {
        string faction = FactionIn([.. factions.Select(f => f.Id)], data.Faction, $"{where}.faction");
        var (field, id, sign) = (data.Toward, data.AwayFrom) switch
        {
            ({ } toward, null) => ("toward", toward, 1),
            (null, { } awayFrom) => ("awayFrom", awayFrom, -1),
            _ => throw new FormatException($"{where} must name the side it moves the faction toward or away from in one of toward and awayFrom."),
        };
        var side = sides.Find(id) is { IsNeutral: false } declared
            ? declared
            : throw new FormatException($"{where}.{field} names '{id}', which is not one of the scenario's sides ({IdsOf(sides.Declared)}).");
        return data.By > 0
            ? new ShiftDisposition(faction, side, sign * data.By)
            : throw new FormatException($"{where}.by must be a whole number more than 0, but is {data.By}.");
    }

    private static FactionOnSide OnSideOf(OnSideData data, string where, List<Faction> factions, Sides sides) =>
        new(FactionIn([.. factions.Select(f => f.Id)], data.Faction, $"{where}.faction"), SideNamed(sides, data.Side, $"{where}.side"));

    /// <summary>
    /// Reads the templates for a faction changing side, each needed once the scenario can move a disposition:
    /// <paramref name="movedBy"/> is where it first says so (<see cref="WhatMovesADisposition"/>), or null. Each side's
    /// joins template is its own, in <paramref name="declared"/>; falling back to neutral is the scenario's.
    /// </summary>
    private static ScenarioTemplates WithJoinTemplates(
        ScenarioTemplates templates, TemplatesData data, IReadOnlyList<SideData> declared, Sides sides, string? movedBy)
    {
        var joins = new Dictionary<string, ChronicleTemplate>(StringComparer.Ordinal);
        for (int i = 0; i < declared.Count; i++)
        {
            string kind = $"joins:{sides.Declared[i].Id}";
            string where = $"sides[{i}].templates.joins";
            if (declared[i].Templates?.Joins is { } text)
            {
                joins[sides.Declared[i].Id] = At(where, () => ChronicleTemplate.Parse(text, ChronicleSlots.Date, ChronicleSlots.Faction).As(kind));
            }
            else if (movedBy is not null)
            {
                throw new FormatException($"{where} is needed, because of {movedBy}.");
            }
        }

        return templates with
        {
            Joins = joins,
            FallsBackToNeutral = NeededTemplate("fallsBackToNeutral", data.FallsBackToNeutral, movedBy, ChronicleSlots.Date, ChronicleSlots.Faction),
        };
    }

    /// <summary>
    /// Where the scenario first says something that can move a faction's disposition, such as "anchors[2].effects[0]",
    /// or null if nothing can: an anchor's shift on a faction that is not fixed, a goal to sway a faction that has a
    /// leader for its envoys to argue with (one that is fixed fails to load), the leader of a faction that is not fixed,
    /// who pulls it (design §5), or the places a faction that is not fixed cares about (design §8).
    /// </summary>
    private static string? WhatMovesADisposition(List<Character> characters, List<Anchor> anchors, List<Faction> factions) =>
        EffectsOf(anchors)
            .Where(e => e.Effect is ShiftDisposition shift && !factions.Exists(f => string.Equals(f.Id, shift.Faction, StringComparison.Ordinal) && f.Fixed))
            .Select(e => e.Where)
            .Concat(SwayGoalsOf(characters, anchors)
                .Where(g => factions.Exists(f => string.Equals(f.Id, g.Goal.Faction, StringComparison.Ordinal) && f.Leader is not null))
                .Select(g => g.Where))
            .Concat(factions.Select((f, i) => f.Leader is not null && !f.Fixed ? $"factions[{i}].leader" : null).OfType<string>())
            .Concat(factions.Select((f, i) => !f.Fixed && f.Cares.Count > 0 ? $"factions[{i}].cares" : null).OfType<string>())
            .FirstOrDefault();

    private sealed record ShiftDispositionData(string Faction, int By, string? Toward = null, string? AwayFrom = null) : EffectData;

    private sealed record OnSideData(string Faction, string Side) : PreconditionData;
}
