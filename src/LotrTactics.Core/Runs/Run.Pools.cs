using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Runs;

/// <summary>Pools, the daily item effects and claims in a run (design §5).</summary>
public sealed partial class Run
{
    private readonly CharacterPools _pools;

    /// <summary>The will and hope <paramref name="character"/> has now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public Pools PoolsOf(string character) => _pools.Of(character);

    /// <summary>Every time a holder claimed an item so far, in the order it happened.</summary>
    public IReadOnlyList<ItemClaim> Claims => _items.Claims;

    /// <summary>
    /// Settles the day's item effects (<see cref="ItemEffects"/>), and writes each will that failed, followed by the items
    /// that character claimed. Both are known to the factions of those travelling with them.
    /// </summary>
    private void SettleItemEffects()
    {
        foreach (var failure in ItemEffects.OneTick(Scenario, _companies, _states, _pools, _items, Tick))
        {
            Write(failure);
        }
    }

    /// <summary>Writes a will that failed, followed by the items that character claimed, known as the failure says.</summary>
    private void Write(WillFailure failure)
    {
        var knownTo = failure.KnownTo.ToList();
        if (failure.Change is { } change)
        {
            Write(change, by: null, knownTo);
        }

        foreach (var claim in failure.Claims)
        {
            Write(
                Scenario.Templates.Claim!,
                knownTo,
                (ChronicleSlots.Holder, Scenario.Character(claim.Holder).Name),
                (ChronicleSlots.Item, Scenario.Item(claim.Item).Name));
        }
    }
}
