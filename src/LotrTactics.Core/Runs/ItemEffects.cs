using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Knowledge;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A character's will failed, or they claimed an item, or both (design §5).
/// </summary>
/// <param name="Change">Their change to corrupted, or null if they were corrupted already.</param>
/// <param name="Claims">The items they claimed, in the scenario's order of items.</param>
/// <param name="KnownTo">
/// The factions of the active characters in the company they were in, themselves included, in the scenario's faction
/// order: those who travel with them see it happen.
/// </param>
internal sealed record WillFailure(StateChange? Change, IReadOnlyList<ItemClaim> Claims, IReadOnlyList<string> KnownTo);

/// <summary>
/// The daily item effects (design §5), settled once a day after encounters and escapes, so they act on whoever holds
/// each item at the end of the day, and what a spent will brings about.
/// </summary>
/// <remarks>
/// <para>
/// First the drains: in the scenario's order of items, each drain lowers its holder's will by its rate, unless the
/// holder is killed. Then each character who put on an item that day loses its worn effect's extra drain as well.
/// </para>
/// <para>
/// Then, in the scenario's order of characters, each who acts claims every item they hold whose claim threshold their
/// will is at or below, unless they have claimed it already. An active character whose will is spent, or who claimed an
/// item, becomes corrupted: their will fails, and they switch side. A subdued character neither claims nor fails while
/// held, but does on the day they are free again if their will is still that low.
/// </para>
/// </remarks>
internal static class ItemEffects
{
    /// <summary>Settles the drains of the day, then the wills they spend (<see cref="SettleWills"/>).</summary>
    /// <param name="companies">The companies where they stand at the end of the tick, which a change of state updates.</param>
    /// <returns>The characters whose will failed or who claimed an item, in the scenario's order of characters.</returns>
    public static List<WillFailure> OneTick(
        Scenario scenario, List<Company> companies, CharacterStates states, CharacterPools pools, ItemHolders items, int tick)
    {
        Drain(scenario, states, pools, items);
        DrainWearers(scenario, states, pools, items, tick);
        return SettleWills(scenario, companies, states, pools, items, tick);
    }

    /// <summary>
    /// Settles what the wills as they stand bring about: claims, and wills failing. Anything else that lowers a will can
    /// call it to settle the outcome at once.
    /// </summary>
    /// <param name="companies">The companies where they stand at the end of the tick, which a change of state updates.</param>
    /// <returns>The characters whose will failed or who claimed an item, in the scenario's order of characters.</returns>
    public static List<WillFailure> SettleWills(
        Scenario scenario, List<Company> companies, CharacterStates states, CharacterPools pools, ItemHolders items, int tick)
    {
        var failures = new List<WillFailure>();
        foreach (var character in scenario.Characters.Select(c => c.Id).Where(states.Acts).ToList())
        {
            double will = pools.Of(character).Will;
            var claimed = items.HeldBy(character)
                .Where(i => !items.IsClaimed(i) && scenario.Item(i).Effects.OfType<Claim>().Any(c => will <= c.WillAtMost))
                .ToList();
            bool fails = states.Of(character) == CharacterState.Active && (claimed.Count > 0 || pools.Of(character).IsSpent(Pool.Will));
            if (!fails && claimed.Count == 0)
            {
                continue;
            }

            var company = companies.Find(c => c.Members.Contains(character, StringComparer.Ordinal))!;
            var knownTo = Detection.FactionsOf(company, scenario, states.Acts);
            var change = fails ? states.Change(character, CharacterState.Corrupted, tick, companies) : null;
            failures.Add(new WillFailure(change, [.. claimed.Select(i => items.Claim(i, tick)!)], knownTo));
        }

        return failures;
    }

    /// <summary>
    /// Lowers the will of each item's holder by the item's drains, in the scenario's order of items. A destroyed item
    /// drains no one.
    /// </summary>
    private static void Drain(Scenario scenario, CharacterStates states, CharacterPools pools, ItemHolders items)
    {
        foreach (var item in scenario.Items)
        {
            string holder = items.HolderOf(item.Id);
            if (items.IsDestroyed(item.Id) || states.Of(holder) == CharacterState.Killed)
            {
                continue;
            }

            foreach (var drain in item.Effects.OfType<Drain>())
            {
                pools.Adjust(holder, Pool.Will, -drain.PerDay);
            }
        }
    }

    /// <summary>
    /// Lowers the will of each character who put on an item today by its worn effect's extra drain, in the order they
    /// put them on, unless they are killed. It falls on whoever wore the item, even if it was taken from them later that day.
    /// </summary>
    private static void DrainWearers(Scenario scenario, CharacterStates states, CharacterPools pools, ItemHolders items, int tick)
    {
        foreach (var worn in items.Wearings.Where(w => w.Tick == tick))
        {
            if (states.Of(worn.Holder) != CharacterState.Killed && Wearing.EffectOf(scenario.Item(worn.Item)) is { } effect)
            {
                pools.Adjust(worn.Holder, Pool.Will, -effect.ExtraDrain);
            }
        }
    }
}
