using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A character's will failed, or they claimed an item, or both, or their hope ran out (design §5).
/// </summary>
/// <param name="Change">
/// Their change to corrupted, or to gave up if their hope ran out, or null if they claimed an item while corrupted already.
/// </param>
/// <param name="Claims">The items they claimed, in the scenario's order of items.</param>
/// <param name="KnownTo">
/// The factions of the active characters in the company they were in, themselves included, in the scenario's faction
/// order: those who travel with them see it happen.
/// </param>
internal sealed record PoolFailure(StateChange? Change, IReadOnlyList<ItemClaim> Claims, IReadOnlyList<string> KnownTo);

/// <summary>
/// The daily item effects (design §5), settled once a day after encounters and escapes, so they act on whoever holds
/// each item at the end of the day, and what a spent pool brings about.
/// </summary>
/// <remarks>
/// <para>
/// First the drains: in the scenario's order of items, each drain lowers its holder's will by its rate, unless the
/// holder is killed. Then each character who put on an item that day loses its worn effect's extra drain as well. Then
/// each item that has come back to its maker lowers the hope of those hostile to them (<see cref="ReturnedItems.DrainHope"/>).
/// </para>
/// <para>
/// Then, in the scenario's order of characters, each who acts claims every item they hold whose claim threshold their
/// will is at or below, unless they have claimed it already. An active character whose will is spent, or who claimed an
/// item, becomes corrupted: their will fails, and they switch to the side what corrupted them names. A subdued
/// character neither claims nor fails while held, but does on the day they are free again if their will is still that
/// low.
/// </para>
/// <para>
/// An active character whose hope is spent gives up, and stays where they are. Will comes first: one who claimed an item,
/// or whose will is spent too, is corrupted and does not give up. No one does both in a day: one who is active again the
/// same day, because an anchor brought them back, waits for the next day to do the other. Like a spent will, a spent hope
/// waits while its holder is subdued, and it counts for nothing while they are corrupted, since neither is active.
/// </para>
/// </remarks>
internal static class ItemEffects
{
    /// <summary>Settles the drains of the day, then what the pools as they stand bring about (<see cref="SettlePools"/>).</summary>
    /// <returns>The characters whose will failed, who claimed an item or who gave up, in the scenario's order of characters.</returns>
    public static List<PoolFailure> OneTick(TickContext context)
    {
        Drain(context);
        DrainWearers(context);
        ReturnedItems.DrainHope(context);
        return SettlePools(context);
    }

    /// <summary>
    /// Settles what the pools as they stand bring about: claims, wills failing, and characters giving up. Anything else that
    /// lowers a pool can call it to settle the outcome at once.
    /// </summary>
    /// <returns>
    /// The characters whose will failed, who claimed an item or who gave up, in the scenario's order of characters. A change
    /// of state updates the companies.
    /// </returns>
    public static List<PoolFailure> SettlePools(TickContext context)
    {
        var (scenario, companies, states, pools, items, tick) =
            (context.Scenario, context.Companies, context.States, context.Pools, context.Items, context.Tick);
        var failures = new List<PoolFailure>();
        foreach (string character in scenario.InCharacterOrder(pools.Spent.Concat(items.Holders)))
        {
            context.Work.CheckedCharacter();
            if (!states.Acts(character))
            {
                continue;
            }

            double will = pools.Of(character).Will;
            var claimed = items.HeldBy(character)
                .Where(i => !items.IsClaimed(i) && scenario.Item(i).Effects.OfType<Claim>().Any(c => will <= c.WillAtMost))
                .ToList();
            bool active = states.Of(character) == CharacterState.Active;
            bool fails = active && (claimed.Count > 0 || pools.Of(character).IsSpent(Pool.Will)) && !BecameToday(character, CharacterState.GaveUp);
            bool givesUp = active && !fails && pools.Of(character).IsSpent(Pool.Hope) && !BecameToday(character, CharacterState.Corrupted);
            if (active && !fails)
            {
                // An active character claims an item only as their will fails.
                claimed.Clear();
            }

            if (!fails && !givesUp && claimed.Count == 0)
            {
                continue;
            }

            var company = companies.CompanyOf(character)!;
            var knownTo = states.FactionsOf(company);
            var change = fails ? states.Change(character, CharacterState.Corrupted, tick, companies, corruptedTo: CorruptedTo(character, context))
                : givesUp ? states.Change(character, CharacterState.GaveUp, tick, companies)
                : null;
            failures.Add(new PoolFailure(change, [.. claimed.Select(i => items.Claim(i, tick)!)], knownTo));
        }

        return failures;

        bool BecameToday(string character, CharacterState state) =>
            states.Changes.Any(c => c.Tick == tick && c.To == state && string.Equals(c.Character, character, StringComparison.Ordinal));
    }

    /// <summary>
    /// The side <paramref name="character"/>, whose will fails, is corrupted to (spec "Corruption to a named side"): the
    /// side named by the item they hold that corrupts most strongly (<see cref="Item.StrongestCorrupting"/>), or with none
    /// held, by the last thing that lowered their will.
    /// </summary>
    private static Side CorruptedTo(string character, TickContext context) =>
        Item.StrongestCorrupting(context.Items.HeldBy(character).Select(context.Scenario.Item))?.CorruptsTo
        ?? context.Pools.WillLastLoweredToward(character)
        ?? throw new InvalidOperationException($"Nothing names the side '{character}' is corrupted to.");

    /// <summary>
    /// Lowers the will of each item's holder by the item's drains, in the scenario's order of items. A destroyed item
    /// drains no one.
    /// </summary>
    private static void Drain(TickContext context)
    {
        var (states, pools, items) = (context.States, context.Pools, context.Items);
        foreach (var item in context.Scenario.Items)
        {
            string holder = items.HolderOf(item.Id);
            if (items.IsDestroyed(item.Id) || states.Of(holder) == CharacterState.Killed)
            {
                continue;
            }

            foreach (var drain in item.Effects.OfType<Drain>())
            {
                pools.Adjust(holder, Pool.Will, -drain.PerDay, item.CorruptsTo);
            }
        }
    }

    /// <summary>
    /// Lowers the will of each character who put on an item today by its worn effect's extra drain, in the order they
    /// put them on, unless they are killed. It falls on whoever wore the item, even if it was taken from them later that day.
    /// </summary>
    private static void DrainWearers(TickContext context)
    {
        foreach (var worn in context.Items.Wearings.Where(w => w.Tick == context.Tick))
        {
            var item = context.Scenario.Item(worn.Item);
            if (context.States.Of(worn.Holder) != CharacterState.Killed && Wearing.EffectOf(item) is { } effect)
            {
                context.Pools.Adjust(worn.Holder, Pool.Will, -effect.ExtraDrain, item.CorruptsTo);
            }
        }
    }
}
