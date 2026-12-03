using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The worn effect of an item (design §5), one of its "effects" (see ScenarioFile.Items.cs):
/// <code>
/// { "kind": "worn",
///   "stealthBonus": 5,       // rating points added to the wearer's stealth; more than 0
///   "extraDrain": 5,         // how much more the wearer's will falls on a day they wear it; 0 or more
///   "signalTo": "faction-id", // the faction each use sends a signal to, which learns where the wearer is
///   "signalledBonus": 5      // rating points added to that faction's perception against the wearer, in place of the
///                            // stealth bonus; 0 or more, 0 if left out
/// }
/// </code>
/// A scenario with an item that can be worn needs the template for putting it on, and, if wearing it drains the will,
/// the one for a will failing (see ScenarioFile.Pools.cs):
/// <code>
/// "templates": { "worn": "{date}: {holder} ... {item} ..." }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static Worn ToWorn(WornData data, string where) =>
        new(
            data.StealthBonus > 0 ? data.StealthBonus : throw new FormatException($"{where}.stealthBonus must be more than 0, but is {data.StealthBonus}."),
            data.ExtraDrain >= 0 ? data.ExtraDrain : throw new FormatException($"{where}.extraDrain must be 0 or more, but is {data.ExtraDrain}."),
            data.SignalTo,
            data.SignalledBonus >= 0 ? data.SignalledBonus : throw new FormatException($"{where}.signalledBonus must be 0 or more, but is {data.SignalledBonus}."));

    /// <summary>Checks that every faction a worn effect sends its signal to is one of the scenario's factions.</summary>
    private static void CheckSignalledFactions(ScenarioList<Item> items, List<Faction> factions)
    {
        foreach (var (worn, where) in WornEffects(items))
        {
            if (!factions.Exists(f => string.Equals(f.Id, worn.SignalTo, StringComparison.Ordinal)))
            {
                throw new FormatException($"{where}.signalTo names '{worn.SignalTo}', which is not one of the scenario's factions.");
            }
        }
    }

    private static ScenarioTemplates WithWornTemplate(ScenarioTemplates templates, TemplatesData data, ScenarioList<Item> items)
    {
        string? worn = WornEffects(items).Select(w => w.Where).FirstOrDefault();
        return templates with
        {
            Worn = data.Worn is { } text
                ? At("templates.worn", () => ChronicleTemplate.Parse(text, ChronicleSlots.Date, ChronicleSlots.Holder, ChronicleSlots.Item).As("worn"))
                : worn is not null ? throw new FormatException($"templates.worn is needed, because an item can be worn: {worn}.")
                : null,
        };
    }

    /// <summary>Every worn effect of <paramref name="items"/>, with where it is in the file.</summary>
    private static IEnumerable<(Worn Effect, string Where)> WornEffects(ScenarioList<Item> items) =>
        items.SelectMany((item, i) => item.Effects.Select((effect, n) => (Effect: effect, Where: $"{items.WhereIs(i)}.effects[{n}]")))
            .Where(e => e.Effect is Worn)
            .Select(e => ((Worn)e.Effect, e.Where));

    private sealed record WornData(double StealthBonus, double ExtraDrain, string SignalTo, double SignalledBonus = 0) : ItemEffectData;
}
