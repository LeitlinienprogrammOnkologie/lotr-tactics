using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Dispositions that move during a run (design §5, spec "Dispositions and sides"). An anchor's effect can shift a
/// faction's disposition, and its precondition can be a faction's side:
/// <code>
/// { "kind": "shiftDisposition", "faction": "faction-id",
///   "by": 20 }                       // a whole number other than 0: up, towards good, if more than 0, down if less
/// { "kind": "onSide", "faction": "faction-id",
///   "side": "good" }                 // or "evil" or "neutral": the side the faction is on when the anchor is considered
/// </code>
/// A faction marked <c>"fixed": true</c> never moves: a shift on it is skipped, and the chronicle notes it.
/// The templates for a faction changing side, needed once the scenario can move a disposition, as an anchor's shift on a
/// faction that is not fixed can, and so can a goal to sway a faction that has a leader (see ScenarioFile.Envoys.cs), the
/// leader of a faction that is not fixed, who pulls it each day (<see cref="SwayRules.LeaderPull"/>), and harm to the
/// places such a faction cares about (ScenarioFile.Cares.cs):
/// <code>
/// "templates": {
///   "joinsGood": "{date}: {faction} ...",           // its disposition reached +60
///   "joinsEvil": "{date}: {faction} ...",           // its disposition reached -60
///   "fallsBackToNeutral": "{date}: {faction} ..."   // its disposition came back inside ±30 from a side
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static ShiftDisposition ShiftDispositionOf(ShiftDispositionData data, string where, List<Faction> factions) =>
        new(
            FactionIn([.. factions.Select(f => f.Id)], data.Faction, $"{where}.faction"),
            data.By is not 0 ? data.By : throw new FormatException($"{where}.by must be a whole number other than 0, but is 0."));

    private static FactionOnSide OnSideOf(OnSideData data, string where, List<Faction> factions) =>
        new(FactionIn([.. factions.Select(f => f.Id)], data.Faction, $"{where}.faction"), SideNamed(data.Side, $"{where}.side"));

    /// <summary>
    /// Reads the templates for a faction changing side, each needed once the scenario can move a disposition
    /// (<see cref="WhatMovesADisposition"/>).
    /// </summary>
    private static ScenarioTemplates WithSideTemplates(
        ScenarioTemplates templates, TemplatesData data, List<Character> characters, List<Anchor> anchors, List<Faction> factions)
    {
        string? neededBy = WhatMovesADisposition(characters, anchors, factions);
        return templates with
        {
            JoinsGood = NeededTemplate("joinsGood", data.JoinsGood, neededBy, ChronicleSlots.Date, ChronicleSlots.Faction),
            JoinsEvil = NeededTemplate("joinsEvil", data.JoinsEvil, neededBy, ChronicleSlots.Date, ChronicleSlots.Faction),
            FallsBackToNeutral = NeededTemplate("fallsBackToNeutral", data.FallsBackToNeutral, neededBy, ChronicleSlots.Date, ChronicleSlots.Faction),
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

    private sealed record ShiftDispositionData(string Faction, int By) : EffectData;

    private sealed record OnSideData(string Faction, string Side) : PreconditionData;
}
