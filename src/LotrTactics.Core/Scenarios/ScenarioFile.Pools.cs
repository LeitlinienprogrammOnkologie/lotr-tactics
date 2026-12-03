using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The pools a character starts with (design §5), optional:
/// <code>
/// "characters": [ { "id": "...", ..., "pools": { "will": 0-100, "hope": 0-100 } } ]   // each starts at 100 if left out
/// </code>
/// A character whose will is spent becomes corrupted, and a holder may claim an item (see ScenarioFile.Items.cs), so a
/// scenario where that can happen needs their templates:
/// <code>
/// "templates": {
///   "corrupted": "{date}: {character} ...",        // a character's will fails; needed once a will can run out
///   "claim": "{date}: {holder} ... {item} ..."     // a holder claims an item; needed once an item has a claim effect
/// }
/// </code>
/// A character whose hope is spent gives up, so a scenario where a hope can run out, because an anchor lowers one, an item
/// back with its maker drains it (see ScenarioFile.Makers.cs) or one starts at 0, needs the "gaveUp" template (see
/// ScenarioFile.AnchorEffects.cs). Incidents never spend a pool.
/// </summary>
public static partial class ScenarioFile
{
    private static Pools ToPools(PoolsData? data, string where)
    {
        return data is null ? Pools.Full : new Pools(Pool(data.Will, "will"), Pool(data.Hope, "hope"));

        double Pool(double? value, string name) =>
            value switch
            {
                null => Pools.Highest,
                >= Pools.Lowest and <= Pools.Highest => value.Value,
                _ => throw new FormatException($"{where}.{name} must be from {Pools.Lowest} to {Pools.Highest}, but is {value}."),
            };
    }

    private static ScenarioTemplates WithWillTemplates(ScenarioTemplates templates, TemplatesData data, ScenarioList<Character> characters, ScenarioList<Item> items)
    {
        var effects = EffectsOf<ItemEffect>(items).ToList();
        string? willRunsOut =
            effects.Where(e => e.Effect is Drain or Claim or Worn { ExtraDrain: > 0 }).Select(e => $"{e.Where} drains or claims it").FirstOrDefault()
            ?? characters.Select((c, i) => (c.Pools, i)).Where(c => c.Pools.IsSpent(Pool.Will)).Select(c => $"{characters.WhereIs(c.i)}.pools.will starts at 0").FirstOrDefault();
        string? claims = effects.Where(e => e.Effect is Claim).Select(e => e.Where).FirstOrDefault();

        return templates with
        {
            Corrupted = data.Corrupted is { } corrupted
                ? At("templates.corrupted", () => ChronicleTemplate.Parse(corrupted, ChronicleSlots.Date, ChronicleSlots.Character).As("corrupted"))
                : willRunsOut is not null ? throw new FormatException($"templates.corrupted is needed, because a will can run out: {willRunsOut}.")
                : null,
            Claim = data.Claim is { } claim
                ? At("templates.claim", () => ChronicleTemplate.Parse(claim, ChronicleSlots.Date, ChronicleSlots.Holder, ChronicleSlots.Item).As("claim"))
                : claims is not null ? throw new FormatException($"templates.claim is needed, because an item has a claim effect: {claims}.")
                : null,
        };
    }

    /// <summary>
    /// Checks that every character whose will starts spent, and so is corrupted on the first day, holds an item that can
    /// corrupt, which names the side they switch to (spec "Corruption to a named side").
    /// </summary>
    private static void CheckSpentWillsNameASide(ScenarioList<Character> characters, List<Item> items)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            string id = characters[i].Id;
            if (characters[i].Pools.IsSpent(Pool.Will) && !items.Exists(item => item.CanCorrupt && string.Equals(item.Holder, id, StringComparison.Ordinal)))
            {
                throw new FormatException(
                    $"{characters.WhereIs(i)}.pools.will starts at 0, so '{id}' is corrupted at once, but holds no item that can corrupt to name the side they switch to.");
            }
        }
    }

    /// <summary>
    /// Checks that a scenario where a hope can run out has the template for giving up, which is read with those for anchors'
    /// effects (<see cref="WithAnchorTemplates"/>).
    /// </summary>
    private static void CheckGaveUpTemplate(ScenarioTemplates templates, ScenarioList<Character> characters, ScenarioList<Item> items, ScenarioList<Anchor> anchors)
    {
        string? hopeRunsOut =
            EffectsOf(anchors).Where(e => e.Effect is AdjustPool { Pool: Pool.Hope, By: < 0 }).Select(e => $"{e.Where} lowers it").FirstOrDefault()
            ?? EffectsOf<ReturnedToMaker>(items).Where(e => e.Effect.HopeDrainPerDay > 0).Select(e => $"{e.Where} lowers it").FirstOrDefault()
            ?? characters.Select((c, i) => (c.Pools, i)).Where(c => c.Pools.IsSpent(Pool.Hope)).Select(c => $"{characters.WhereIs(c.i)}.pools.hope starts at 0").FirstOrDefault();
        if (templates.GaveUp is null && hopeRunsOut is not null)
        {
            throw new FormatException($"templates.gaveUp is needed, because a hope can run out: {hopeRunsOut}.");
        }
    }

    private sealed record PoolsData(double? Will = null, double? Hope = null);
}
