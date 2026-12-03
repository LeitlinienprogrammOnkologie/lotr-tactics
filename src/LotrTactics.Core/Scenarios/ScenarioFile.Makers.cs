using System.Globalization;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// An item's maker, and the returned to maker effect (design §5), one of its "effects" (see ScenarioFile.Items.cs):
/// <code>
/// "items": [ { "id": "...", ...,
///   "maker": "character-id",        // optional, but needed for this effect: who made it
///   "effects": [
///     { "kind": "returnedToMaker",  // what the maker holding it again brings; one of the three at least
///       "strengthBy": 200,          // each army of the maker's faction gains this many troops, a whole number, and
///       "moraleBy": 10,             // this much morale, once, the first time they hold it again; each more than 0
///       "hopeDrainPerDay": 1 }      // the hope of every character on a side hostile to the maker's falls by this much
///   ] } ]                           // each day they hold it; more than 0
/// </code>
/// A maker who holds the item when the run starts gets nothing from it until they have lost it and hold it again. The
/// templates the effect needs:
/// <code>
/// "templates": {
///   "returnedToMaker": "{date}: {holder} ... {item} ...",   // the first time the maker, {holder}, holds it again
///   "gaveUp": "{date}: {character} ..."                     // needed if it drains hope (see ScenarioFile.Pools.cs)
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>The maker the item at <paramref name="where"/> names, which one of its <paramref name="effects"/> can need.</summary>
    private static string? MakerOf(ItemData item, List<ItemEffect> effects, string where, List<Character> characters)
    {
        int needs = effects.FindIndex(e => e is ReturnedToMaker);
        return item.Maker is { } maker ? CharacterIn(characters, maker, $"{where}.maker")
            : needs >= 0 ? throw new FormatException($"{where}.maker is needed, because of {where}.effects[{needs}]: name the character who made the item.")
            : null;
    }

    private static ReturnedToMaker ToReturnedToMaker(ReturnedToMakerData data, string where)
    {
        if (data is { StrengthBy: null, MoraleBy: null, HopeDrainPerDay: null })
        {
            throw new FormatException($"{where} needs a \"strengthBy\", a \"moraleBy\" or a \"hopeDrainPerDay\".");
        }

        return new ReturnedToMaker(
            (int)MoreThanNothing(data.StrengthBy, "strengthBy"),
            MoreThanNothing(data.MoraleBy, "moraleBy"),
            MoreThanNothing(data.HopeDrainPerDay, "hopeDrainPerDay"));

        double MoreThanNothing(double? value, string name) =>
            value is null or > 0
                ? value ?? 0
                : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"{where}.{name} must be more than 0, but is {value}."));
    }

    private static ScenarioTemplates WithReturnedTemplate(ScenarioTemplates templates, TemplatesData data, ScenarioList<Item> items) =>
        templates with
        {
            ReturnedToMaker = NeededTemplate(
                "returnedToMaker",
                data.ReturnedToMaker,
                EffectsOf<ReturnedToMaker>(items).Select(e => e.Where).FirstOrDefault(),
                ChronicleSlots.Date, ChronicleSlots.Holder, ChronicleSlots.Item),
        };

    private sealed record ReturnedToMakerData(int? StrengthBy = null, double? MoraleBy = null, double? HopeDrainPerDay = null) : ItemEffectData;
}
