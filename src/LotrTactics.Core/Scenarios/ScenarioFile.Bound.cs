using System.Globalization;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The bound effect of an item (design §5), one of its "effects" (see ScenarioFile.Items.cs):
/// <code>
/// { "kind": "bound",
///   "characters": [ "character-id", ... ],   // optional: those killed when the item is destroyed
///   "factions": [ "faction-id", ... ],       // optional: those whose armies lose morale when it is; one of the two is needed
///   "moraleLoss": 60 }                       // only and always with factions: how much morale each of their armies loses,
///                                            // more than 0; an army's morale stays 0 or more
/// </code>
/// An item can have several, for armies that lose different amounts, but no character or faction is bound to it twice. The
/// templates they need:
/// <code>
/// "templates": {
///   "boundKilled": "{date}: {character} ... {item} ...",   // needed once a character is bound to an item
///   "boundMoraleLost": "{date}: {army} ... {item} ..."     // needed once a faction is bound to an item
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>A bound effect, whose factions and whether it binds anyone twice <see cref="CheckBound"/> checks once factions are read.</summary>
    private static Bound ToBound(BoundData data, string where, List<Character> characters)
    {
        var bound = new Bound(
            [.. (data.Characters ?? []).Select((c, n) => CharacterIn(characters, c, $"{where}.characters[{n}]"))],
            data.Factions ?? [],
            data.MoraleLoss ?? 0);
        if (bound.Characters.Count == 0 && bound.Factions.Count == 0)
        {
            throw new FormatException($"{where} must name at least one character or faction.");
        }

        return (bound.Factions.Count, data.MoraleLoss) switch
        {
            (0, not null) => throw new FormatException($"{where}.moraleLoss is only for a bound effect that names factions."),
            ( > 0, null) => throw new FormatException($"{where}.moraleLoss is needed: how much morale each army of its factions loses."),
            ( > 0, not > 0) => throw new FormatException(string.Create(
                CultureInfo.InvariantCulture, $"{where}.moraleLoss must be more than 0, but is {data.MoraleLoss}.")),
            _ => bound,
        };
    }

    /// <summary>Checks that every faction bound to an item is one of the scenario's, and that no item binds a character or faction twice.</summary>
    private static void CheckBound(ScenarioList<Item> items, List<Faction> factions)
    {
        for (int i = 0; i < items.Count; i++)
        {
            var characters = new HashSet<string>(StringComparer.Ordinal);
            var bound = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (effect, where) in EffectsOf<Bound>(items, i))
            {
                for (int n = 0; n < effect.Characters.Count; n++)
                {
                    if (!characters.Add(effect.Characters[n]))
                    {
                        throw new FormatException($"{where}.characters[{n}] names '{effect.Characters[n]}', who is bound to the item already.");
                    }
                }

                for (int n = 0; n < effect.Factions.Count; n++)
                {
                    if (!bound.Add(FactionIn([.. factions.Select(f => f.Id)], effect.Factions[n], $"{where}.factions[{n}]")))
                    {
                        throw new FormatException($"{where}.factions[{n}] names '{effect.Factions[n]}', which is bound to the item already.");
                    }
                }
            }
        }
    }

    private static ScenarioTemplates WithBoundTemplates(ScenarioTemplates templates, TemplatesData data, ScenarioList<Item> items)
    {
        return templates with
        {
            BoundKilled = NeededTemplate(
                "boundKilled", data.BoundKilled, NeededBy(b => b.Characters.Count > 0), ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Item),
            BoundMoraleLost = NeededTemplate(
                "boundMoraleLost", data.BoundMoraleLost, NeededBy(b => b.Factions.Count > 0), ChronicleSlots.Date, ChronicleSlots.Army, ChronicleSlots.Item),
        };

        string? NeededBy(Func<Bound, bool> needs) => EffectsOf<Bound>(items).Where(e => needs(e.Effect)).Select(e => e.Where).FirstOrDefault();
    }

    private sealed record BoundData(IReadOnlyList<string>? Characters = null, IReadOnlyList<string>? Factions = null, double? MoraleLoss = null) : ItemEffectData;
}
