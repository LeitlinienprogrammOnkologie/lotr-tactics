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
    /// Settles the items that came back to their makers (<see cref="ReturnedItems"/>), then the day's item effects
    /// (<see cref="ItemEffects"/>), and writes each return, each will that failed, followed by the items that character
    /// claimed, and each character who gave up. All are known to the factions of those travelling with them, and a return
    /// to the maker's faction too.
    /// </summary>
    private void SettleItemEffects()
    {
        foreach (var returned in ReturnedItems.Settle(Now))
        {
            Write(returned);
        }

        foreach (var failure in ItemEffects.OneTick(Now))
        {
            Write(failure);
        }
    }

    /// <summary>
    /// Writes a will that failed, followed by the items that character claimed, or a character giving up, known as the
    /// failure says.
    /// </summary>
    private void Write(PoolFailure failure)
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
