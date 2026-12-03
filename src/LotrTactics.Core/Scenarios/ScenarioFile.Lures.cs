using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The lure effect of an item (design §5), one of its "effects" (see ScenarioFile.Items.cs):
/// <code>
/// { "kind": "lure", "strength": 2, "range": 1 }   // strength more than 0; range in travel days, 0 or more
/// </code>
/// A scenario with a lure needs the template for an attempt to take the item:
/// <code>
/// "templates": { "lureAttempt": "{date}: {character} ... {item} ... {holder}." }   // who tries to take it, the item, its holder
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static Lure ToLure(LureData data, string where) =>
        !(data.Strength > 0) ? throw new FormatException($"{where}.strength must be more than 0, but is {data.Strength}.")
        : data.Range < 0 ? throw new FormatException($"{where}.range must be 0 or more, but is {data.Range}.")
        : new Lure(data.Strength, data.Range);

    private static ScenarioTemplates WithLureTemplates(ScenarioTemplates templates, TemplatesData data, ScenarioList<Item> items)
    {
        string? lures = items
            .SelectMany((item, i) => item.Effects.Select((effect, n) => (Effect: effect, Where: $"{items.WhereIs(i)}.effects[{n}]")))
            .Where(e => e.Effect is Lure)
            .Select(e => e.Where)
            .FirstOrDefault();

        return templates with
        {
            LureAttempt = data.LureAttempt is { } text
                ? At("templates.lureAttempt", () => ChronicleTemplate.Parse(
                    text, ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Item, ChronicleSlots.Holder).As("lureAttempt"))
                : lures is not null ? throw new FormatException($"templates.lureAttempt is needed, because an item has a lure effect: {lures}.")
                : null,
        };
    }

    private sealed record LureData(double Strength, decimal Range) : ItemEffectData;
}
