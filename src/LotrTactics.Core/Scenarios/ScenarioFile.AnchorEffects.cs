using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The effects an anchor can apply when it fires (design §4), besides moving characters and joining or leaving
/// companies (see ScenarioFile.Anchors.cs). Each goes in an anchor's "effects" list:
/// <code>
/// { "kind": "changeState", "character": "character-id",
///   "state": "active" | "corrupted" | "subdued" | "gaveUp" | "killed",
///   "byCompanyOf": "character-id",   // only and always for "subdued" and "killed": whose company holds or kills them
///   "forGood": true }                // optional, only for "gaveUp" and "killed": the change can never be undone
/// </code>
/// An effect that can no longer apply when its anchor fires, such as one on a character who has been killed, is
/// skipped, and the chronicle notes it. The templates the effects need:
/// <code>
/// "templates": {
///   "effectSkipped": "{date}: ... {anchor} ... {subject} ...",   // needed once an anchor has effects; {subject} is a character or item
///   "gaveUp": "{date}: {character} ...",                          // needed once an anchor can make a character give up
///   "restored": "{date}: {character} ..."                         // needed once an anchor can make a character active again
/// }
/// </code>
/// An anchor that subdues needs the "subdued" and "escape" templates, one that kills the "killed" template, and one that
/// corrupts the "corrupted" template (see ScenarioFile.Sides.cs and ScenarioFile.Pools.cs).
/// </summary>
public static partial class ScenarioFile
{
    private static ChangeState ChangeStateOf(ChangeStateData data, string where, List<Character> characters)
    {
        string character = CharacterIn(characters, data.Character, $"{where}.character");
        var to = data.State switch
        {
            "active" => CharacterState.Active,
            "corrupted" => CharacterState.Corrupted,
            "subdued" => CharacterState.Subdued,
            "gaveUp" => CharacterState.GaveUp,
            "killed" => CharacterState.Killed,
            _ => throw new FormatException(
                $"{where}.state must be \"active\", \"corrupted\", \"subdued\", \"gaveUp\" or \"killed\", but is '{data.State}'."),
        };

        bool hasOtherSide = to is CharacterState.Subdued or CharacterState.Killed;
        string? by = data.ByCompanyOf switch
        {
            null when hasOtherSide => throw new FormatException(
                $"{where}.byCompanyOf is needed: the character whose company {(to == CharacterState.Subdued ? "holds" : "kills")} '{character}'."),
            null => null,
            _ when !hasOtherSide => throw new FormatException($"{where}.byCompanyOf is only for a change to \"subdued\" or \"killed\"."),
            var other when string.Equals(other, character, StringComparison.Ordinal) =>
                throw new FormatException($"{where}.byCompanyOf names '{other}', the character whose state changes."),
            var other => CharacterIn(characters, other, $"{where}.byCompanyOf"),
        };

        if (data.ForGood && !StateRules.CanBeForGood(to))
        {
            throw new FormatException($"{where}.forGood is only for a change to \"gaveUp\" or \"killed\".");
        }

        return new ChangeState(character, to, by, data.ForGood);
    }

    /// <summary>Reads the templates the scenario's anchor effects need, and checks those they share with other events.</summary>
    private static ScenarioTemplates WithAnchorTemplates(ScenarioTemplates templates, TemplatesData data, List<Anchor> anchors)
    {
        var effects = anchors
            .SelectMany((anchor, i) => anchor.Effects.Select((effect, n) => (Effect: effect, Where: $"anchors[{i}].effects[{n}]")))
            .ToList();

        templates = templates with
        {
            GaveUp = Template("gaveUp", data.GaveUp, NeededBy(e => e is ChangeState { To: CharacterState.GaveUp }), ChronicleSlots.Date, ChronicleSlots.Character),
            Restored = Template("restored", data.Restored, NeededBy(e => e is ChangeState { To: CharacterState.Active }), ChronicleSlots.Date, ChronicleSlots.Character),
            EffectSkipped = Template(
                "effectSkipped", data.EffectSkipped, NeededBy(_ => true), ChronicleSlots.Date, ChronicleSlots.Anchor, ChronicleSlots.Subject),
        };

        Check("subdued", templates.Subdued, NeededBy(e => e is ChangeState { To: CharacterState.Subdued }));
        Check("escape", templates.Escape, NeededBy(e => e is ChangeState { To: CharacterState.Subdued }));
        Check("killed", templates.Killed, NeededBy(e => e is ChangeState { To: CharacterState.Killed }));
        Check("corrupted", templates.Corrupted, NeededBy(e => e is ChangeState { To: CharacterState.Corrupted }));
        return templates;

        string? NeededBy(Func<AnchorEffect, bool> needs) => effects.Where(e => needs(e.Effect)).Select(e => e.Where).FirstOrDefault();

        static ChronicleTemplate? Template(string key, string? text, string? neededBy, params string[] slots) =>
            text is not null ? At($"templates.{key}", () => ChronicleTemplate.Parse(text, slots))
            : neededBy is not null ? throw new FormatException($"templates.{key} is needed, because of {neededBy}.")
            : null;

        static void Check(string key, ChronicleTemplate? template, string? neededBy)
        {
            if (template is null && neededBy is not null)
            {
                throw new FormatException($"templates.{key} is needed, because of {neededBy}.");
            }
        }
    }

    private sealed record ChangeStateData(string Character, string State, string? ByCompanyOf = null, bool ForGood = false) : EffectData;
}
