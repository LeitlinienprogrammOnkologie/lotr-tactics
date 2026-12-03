using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The effects an anchor can apply when it fires (design §4), besides moving characters and joining or leaving
/// companies (see ScenarioFile.Anchors.cs). Each goes in an anchor's "effects" list:
/// <code>
/// { "kind": "changeState", "character": "character-id",
///   "state": "active" | "corrupted" | "subdued" | "gaveUp" | "killed",
///   "side": "side-id",               // only and always for "corrupted": the side they are corrupted to
///   "byCompanyOf": "character-id",   // only and always for "subdued" and "killed": whose company holds or kills them
///   "permanent": true }              // optional, only for "gaveUp" and "killed": the change can never be undone
/// { "kind": "transferItem", "item": "item-id", "to": "character-id",
///   "from": "character-id",          // optional: only if this character still holds it
///   "byForce": true }                // optional: taken, even if the holder has claimed it; otherwise handed over
/// { "kind": "destroyItem", "item": "item-id",            // an item with restrictedDestruction: only at its place; one
///                                  // with bound: brings down those it names (see ScenarioFile.Bound.cs)
///   "holder": "character-id",        // optional: only if this character still holds it
///   "byForce": true }                // optional: destroyed even if the holder has claimed it
/// { "kind": "adjustPool", "character": "character-id", "pool": "will" | "hope",
///   "by": -20,                       // not 0: up if more than 0, down if less; the pool stays from 0 to 100
///   "corruptsTo": "side-id" }        // only and always for lowering a will: the side they are corrupted to if it runs
///                                    // out while they hold no item that can corrupt
/// { "kind": "rewriteGoals", "character": "character-id",
///   "goals": [ ... ] }               // in place of all their goals, as a character's "goals" are written; may be empty
/// { "kind": "plantBelief", "faction": "faction-id",       // the faction comes to believe, true or false, either
///   "characters": [ "character-id", ... ],                 // that these characters are
///   "place": "place-id" }                                  //   at this place, or, left out, where each truly is
/// { "kind": "plantBelief", "faction": "faction-id",       // or
///   "item": "item-id",                                     // that this item is held by
///   "holder": "character-id" }                             //   this character, or, left out, by whoever truly holds it
/// </code>
/// An effect that can no longer apply when its anchor fires, such as one on a character who has been killed, is
/// skipped, and the chronicle notes it. The templates the effects need:
/// <code>
/// "templates": {
///   "effectSkipped": "{date}: ... {anchor} ... {subject} ...",   // needed once an anchor has effects; {subject} is a character or item
///   "gaveUp": "{date}: {character} ...",                          // needed once an anchor can make a character give up, or a hope can run out
///   "restored": "{date}: {character} ..."                         // needed once an anchor can make a character active again
/// }
/// </code>
/// Once a firing anchor's effects have all applied, the pools as they stand are settled: a spent will fails, and an active
/// character whose hope is spent gives up. So an anchor that restores a character whose hope or will is spent also has to
/// raise it, before or after, or they give up or are corrupted again at once.
/// An anchor that subdues needs the "subdued" and "escape" templates, one that kills the "killed" template, and one that
/// corrupts or lowers a will the "corrupted" template (see ScenarioFile.Sides.cs and ScenarioFile.Pools.cs).
/// </summary>
public static partial class ScenarioFile
{
    private static ChangeState ChangeStateOf(ChangeStateData data, string where, List<Character> characters, Sides sides)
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

        if (data.Permanent && !StateRules.CanBePermanent(to))
        {
            throw new FormatException($"{where}.permanent is only for a change to \"gaveUp\" or \"killed\".");
        }

        var side = (data.Side, to) switch
        {
            (null, CharacterState.Corrupted) => throw new FormatException($"{where}.side is needed: the side '{character}' is corrupted to."),
            (null, _) => null,
            (_, not CharacterState.Corrupted) => throw new FormatException($"{where}.side is only for a change to \"corrupted\"."),
            ({ } id, _) => DeclaredSideNamed(sides, id, $"{where}.side"),
        };

        return new ChangeState(character, to, by, data.Permanent, side);
    }

    private static TransferItem TransferItemOf(TransferItemData data, string where, List<Character> characters, List<Item> items)
    {
        string to = CharacterIn(characters, data.To, $"{where}.to");
        string? from = data.From is { } f ? CharacterIn(characters, f, $"{where}.from") : null;
        if (string.Equals(from, to, StringComparison.Ordinal))
        {
            throw new FormatException($"{where}.from names '{from}', who is also the character the item goes to.");
        }

        return new TransferItem(ItemIn(items, data.Item, $"{where}.item"), to, from, data.ByForce);
    }

    private static DestroyItem DestroyItemOf(DestroyItemData data, string where, List<Character> characters, List<Item> items) =>
        new(
            ItemIn(items, data.Item, $"{where}.item"),
            data.Holder is { } holder ? CharacterIn(characters, holder, $"{where}.holder") : null,
            data.ByForce);

    private static AdjustPool AdjustPoolOf(AdjustPoolData data, string where, List<Character> characters, Sides sides)
    {
        var pool = PoolNamed(data.Pool, where);
        if (!double.IsFinite(data.By) || data.By == 0)
        {
            throw new FormatException($"{where}.by must be a number other than 0, but is {data.By}.");
        }

        string character = CharacterIn(characters, data.Character, $"{where}.character");
        bool lowersAWill = pool == Pool.Will && data.By < 0;
        var corruptsTo = data.CorruptsTo switch
        {
            null when lowersAWill => throw new FormatException(
                $"{where}.corruptsTo is needed, because the effect lowers a will: name the side '{character}' is corrupted to if it runs out."),
            null => null,
            _ when !lowersAWill => throw new FormatException($"{where}.corruptsTo is only for an effect that lowers a will."),
            var id => DeclaredSideNamed(sides, id, $"{where}.corruptsTo"),
        };

        return new AdjustPool(character, pool, data.By, corruptsTo);
    }

    /// <summary>The pool an effect at <paramref name="where"/> names as <paramref name="pool"/>: "will" or "hope".</summary>
    private static Pool PoolNamed(string pool, string where) =>
        pool switch
        {
            "will" => Pool.Will,
            "hope" => Pool.Hope,
            _ => throw new FormatException($"{where}.pool must be \"will\" or \"hope\", but is '{pool}'."),
        };

    private static RewriteGoals RewriteGoalsOf(RewriteGoalsData data, string where, List<Character> characters, Map map, List<Item> items)
    {
        string character = CharacterIn(characters, data.Character, $"{where}.character");
        var ids = characters.Select(c => c.Id).ToList();
        var goals = data.Goals.Select((goal, g) => ToGoal(goal, $"{where}.goals[{g}]", character, ids, map)).ToList();
        for (int g = 0; g < goals.Count; g++)
        {
            if (goals[g] is HuntItemGoal hunt)
            {
                _ = ItemIn(items, hunt.Item, $"{where}.goals[{g}].item");
            }
        }

        return new RewriteGoals(character, goals);
    }

    private static AnchorEffect PlantBeliefOf(PlantBeliefData data, string where, List<Character> characters, Map map, List<Item> items, List<Faction> factions)
    {
        string faction = factions.Exists(f => string.Equals(f.Id, data.Faction, StringComparison.Ordinal))
            ? data.Faction
            : throw new FormatException($"{where}.faction names '{data.Faction}', which is not one of the scenario's factions.");
        switch (data)
        {
            case { Characters: { } named, Item: null, Holder: null }:
                return new PlantPositionBelief(
                    faction,
                    named.Count > 0
                        ? named.Select((c, n) => CharacterIn(characters, c, $"{where}.characters[{n}]")).ToList()
                        : throw new FormatException($"{where}.characters must name at least one character."),
                    data.Place is { } place ? PlaceOn(map, place, $"{where}.place") : null);
            case { Item: { } item, Characters: null, Place: null }:
                return new PlantHolderBelief(
                    faction,
                    ItemIn(items, item, $"{where}.item"),
                    data.Holder is { } holder ? CharacterIn(characters, holder, $"{where}.holder") : null);
            default:
                throw new FormatException(
                    $"{where} must be about either \"characters\" (with an optional \"place\") or an \"item\" (with an optional \"holder\").");
        }
    }

    private static string ItemIn(List<Item> items, string item, string where) =>
        items.Exists(i => string.Equals(i.Id, item, StringComparison.Ordinal))
            ? item
            : throw new FormatException($"{where} names '{item}', which is not one of the scenario's items.");

    /// <summary>Reads the templates the scenario's anchor effects need, and checks those they share with other events.</summary>
    private static ScenarioTemplates WithAnchorTemplates(ScenarioTemplates templates, TemplatesData data, ScenarioList<Anchor> anchors)
    {
        var effects = EffectsOf(anchors);

        templates = templates with
        {
            GaveUp = NeededTemplate("gaveUp", data.GaveUp, NeededBy(e => e is ChangeState { To: CharacterState.GaveUp }), ChronicleSlots.Date, ChronicleSlots.Character),
            Restored = NeededTemplate("restored", data.Restored, NeededBy(e => e is ChangeState { To: CharacterState.Active }), ChronicleSlots.Date, ChronicleSlots.Character),
            EffectSkipped = NeededTemplate(
                "effectSkipped", data.EffectSkipped, NeededBy(_ => true), ChronicleSlots.Date, ChronicleSlots.Anchor, ChronicleSlots.Subject),
        };

        Check("subdued", templates.Subdued, NeededBy(e => e is ChangeState { To: CharacterState.Subdued }));
        Check("escape", templates.Escape, NeededBy(e => e is ChangeState { To: CharacterState.Subdued }));
        Check("killed", templates.Killed, NeededBy(e => e is ChangeState { To: CharacterState.Killed }));
        Check("corrupted", templates.Corrupted, NeededBy(e => e is ChangeState { To: CharacterState.Corrupted } or AdjustPool { Pool: Pool.Will, By: < 0 }));
        return templates;

        string? NeededBy(Func<AnchorEffect, bool> needs) => effects.Where(e => needs(e.Effect)).Select(e => e.Where).FirstOrDefault();

        static void Check(string key, ChronicleTemplate? template, string? neededBy)
        {
            if (template is null && neededBy is not null)
            {
                throw new FormatException($"templates.{key} is needed, because of {neededBy}.");
            }
        }
    }

    /// <summary>Every effect of <paramref name="anchors"/>, in order, with where it is written, such as "anchors[2].effects[0]".</summary>
    private static List<(AnchorEffect Effect, string Where)> EffectsOf(ScenarioList<Anchor> anchors) =>
        anchors.SelectMany((anchor, i) => anchor.Effects.Select((effect, n) => (Effect: effect, Where: $"{anchors.WhereIs(i)}.effects[{n}]"))).ToList();

    /// <summary>
    /// Reads the template <paramref name="key"/> from <paramref name="text"/>, with <paramref name="slots"/>; if it is
    /// missing, fails when <paramref name="neededBy"/> names an effect that needs it, and is null otherwise.
    /// </summary>
    private static ChronicleTemplate? NeededTemplate(string key, string? text, string? neededBy, params string[] slots) =>
        text is not null ? At($"templates.{key}", () => ChronicleTemplate.Parse(text, slots).As(key))
        : neededBy is not null ? throw new FormatException($"templates.{key} is needed, because of {neededBy}.")
        : null;

    private sealed record ChangeStateData(string Character, string State, string? ByCompanyOf = null, bool Permanent = false, string? Side = null) : EffectData;

    private sealed record TransferItemData(string Item, string To, string? From = null, bool ByForce = false) : EffectData;

    private sealed record RewriteGoalsData(string Character, IReadOnlyList<GoalData> Goals) : EffectData;

    private sealed record PlantBeliefData(
        string Faction, IReadOnlyList<string>? Characters = null, string? Place = null, string? Item = null, string? Holder = null) : EffectData;

    private sealed record AdjustPoolData(string Character, string Pool, double By, string? CorruptsTo = null) : EffectData;

    private sealed record DestroyItemData(string Item, string? Holder = null, bool ByForce = false) : EffectData;
}
