using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Who holds each item in a run (design §5), and <see cref="Transfer"/>, the one way any item changes hands. Every item
/// starts with the holder the scenario gives it. Whatever passes an item on (captors taking it, later an anchor or the
/// lure of an item) goes through <see cref="Transfer"/>, so the record of transfers is kept in one place.
/// </summary>
internal sealed class ItemHolders
{
    private readonly Scenario _scenario;
    private readonly Dictionary<string, string> _holders = new(StringComparer.Ordinal);
    private readonly List<ItemTransfer> _transfers = [];

    public ItemHolders(Scenario scenario)
    {
        _scenario = scenario;
        foreach (var item in scenario.Items)
        {
            _holders.Add(item.Id, item.Holder);
        }
    }

    /// <summary>Every transfer so far, in the order they happened.</summary>
    public IReadOnlyList<ItemTransfer> Transfers => _transfers;

    /// <summary>The id of the character who holds <paramref name="item"/> now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no item with this id.</exception>
    public string HolderOf(string item) =>
        _holders.TryGetValue(item, out string? holder) ? holder : throw new KeyNotFoundException($"The scenario has no item '{item}'.");

    /// <summary>The ids of the items <paramref name="character"/> holds now, in the scenario's order.</summary>
    public List<string> HeldBy(string character) =>
        _scenario.Items.Select(i => i.Id).Where(i => string.Equals(_holders[i], character, StringComparison.Ordinal)).ToList();

    /// <summary>Passes <paramref name="item"/> to <paramref name="to"/> on <paramref name="tick"/>.</summary>
    /// <returns>The transfer, or null if <paramref name="to"/> holds it already.</returns>
    public ItemTransfer? Transfer(string item, string to, int tick)
    {
        string from = HolderOf(item);
        if (string.Equals(from, to, StringComparison.Ordinal))
        {
            return null;
        }

        var transfer = new ItemTransfer(tick, item, from, to);
        _holders[item] = to;
        _transfers.Add(transfer);
        return transfer;
    }

    /// <summary>
    /// When <paramref name="change"/> subdued or killed a character, the winning side takes what they carried: each of
    /// their items passes to the first active member of the company that overcame them (<see cref="StateChange.By"/>), in
    /// its order, who is on the side opposing theirs. If that company has no such member left, such as when its own
    /// characters were overcome in the same encounter, the items stay with their holder.
    /// </summary>
    /// <param name="companies">The companies as they stand once the change is applied.</param>
    /// <returns>The transfers, in the scenario's order of items.</returns>
    public List<ItemTransfer> TakeFrom(StateChange change, IReadOnlyList<Company> companies, CharacterStates states, int tick)
    {
        if (change.To is not (CharacterState.Subdued or CharacterState.Killed) || change.By is not { } by
            || companies.FirstOrDefault(c => string.Equals(c.Id, by, StringComparison.Ordinal)) is not { } winners)
        {
            return [];
        }

        var side = states.SideOf(change.Character);
        string? taker = winners.Members.FirstOrDefault(m => states.Acts(m) && states.SideOf(m).Opposes(side));
        return taker is null ? [] : HeldBy(change.Character).Select(item => Transfer(item, taker, tick)!).ToList();
    }
}
