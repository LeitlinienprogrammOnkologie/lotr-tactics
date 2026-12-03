using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// What a change of side means at load (spec "What a change of side does"). A scenario that can move a disposition
/// (<see cref="WhatMovesADisposition"/>), or corrupt a character (<see cref="WhatCorrupts"/>), can put its characters
/// on a side though none starts on one, so it needs the templates for encounters and changes of state
/// (ScenarioFile.Sides.cs), for characters at risk in battle (ScenarioFile.Battles.cs) and for the ending rule
/// (ScenarioFile.EndingRule.cs). And two factions' sides can change against each other during a run, so the checks that
/// compare them at the start let through what may hold by the time it matters: a capture goal on a place a faction then
/// on the striver's side owns (ScenarioFile.PlaceGoals.cs), and the leader of an army an anchor adds who is then on
/// another side (ScenarioFile.Leaders.cs).
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>
    /// Where the scenario first says something that can put a character on a side though none starts on one, such as
    /// "anchors[2].effects[0]", or null if a character starts on a side, or nothing can: <paramref name="movedBy"/>, where
    /// it first says something that can move a disposition, if a faction that is not fixed has members; otherwise, where
    /// it first says something that can corrupt a character (<see cref="WhatCorrupts"/>).
    /// </summary>
    private static string? WhatPutsCharactersOnASide(
        List<Character> characters, List<Faction> factions, ScenarioList<Item> items, ScenarioList<Anchor> anchors, Sides sides, string? movedBy) =>
        HasSides(characters, factions, sides) ? null
        : (factions.Exists(f => !f.Fixed && f.Members.Count > 0) ? movedBy : null) ?? WhatCorrupts(items, anchors);

    /// <summary>
    /// Where the scenario first names a side a character can be corrupted to, or null if nothing can corrupt one: an item
    /// that can corrupt, such as "items[0].corruptsTo", or else an anchor effect that corrupts a character or lowers a will.
    /// </summary>
    private static string? WhatCorrupts(ScenarioList<Item> items, ScenarioList<Anchor> anchors) =>
        items.Select((item, i) => item.CanCorrupt ? $"{items.WhereIs(i)}.corruptsTo" : null).OfType<string>()
            .Concat(EffectsOf(anchors)
                .Where(e => e.Effect is ChangeState { To: CharacterState.Corrupted } or AdjustPool { CorruptsTo: not null })
                .Select(e => e.Where))
            .FirstOrDefault();

    /// <summary>
    /// Checks that the scenario has the templates for encounters and changes of state, which it needs because
    /// <paramref name="neededBy"/> can put characters on a side, if not null.
    /// </summary>
    private static void CheckEncounterTemplates(ScenarioTemplates templates, string? neededBy)
    {
        if (neededBy is null)
        {
            return;
        }

        (string Key, object? Template)[] needed =
        [
            ("encounterAtPlace", templates.EncounterAtPlace),
            ("encounterOnRoute", templates.EncounterOnRoute),
            ("subdued", templates.Subdued),
            ("killed", templates.Killed),
            ("escape", templates.Escape),
        ];
        foreach (var (key, template) in needed)
        {
            if (template is null)
            {
                throw new FormatException($"templates.{key} is needed, because {neededBy} can put characters on a side.");
            }
        }
    }

    /// <summary>
    /// Whether the sides of the factions <paramref name="faction"/> and <paramref name="other"/> can change against each
    /// other during a run: they are two factions, not one, at least one of them is not fixed, and the scenario can move a
    /// disposition (<paramref name="movedBy"/> is where it first says so). A character in no faction keeps their side.
    /// </summary>
    private static bool SidesCanChange(string? faction, string? other, List<Faction> factions, string? movedBy)
    {
        return movedBy is not null
            && faction is not null
            && other is not null
            && !string.Equals(faction, other, StringComparison.Ordinal)
            && !(IsFixed(faction) && IsFixed(other));

        bool IsFixed(string id) => factions.Exists(f => string.Equals(f.Id, id, StringComparison.Ordinal) && f.Fixed);
    }
}
