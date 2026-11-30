using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Items;
using LotrTactics.Core.Knowledge;

namespace LotrTactics.Core.Runs;

/// <summary>Items being worn in a run (design §5), and the signals each use sends.</summary>
public sealed partial class Run
{
    /// <summary>Every time a holder put on an item they can wear so far, in the order it happened.</summary>
    public IReadOnlyList<ItemWorn> Wearings => _items.Wearings;

    /// <summary>
    /// Writes a holder putting on an item, known to the factions of those travelling with them and, through the signal,
    /// to the faction the signal goes to, then sends the signal (<see cref="Signal"/>).
    /// </summary>
    private void Write(PutOn putOn)
    {
        Write(
            Scenario.Templates.Worn!,
            [.. putOn.KnownTo],
            (ChronicleSlots.Holder, Scenario.Character(putOn.Worn.Holder).Name),
            (ChronicleSlots.Item, Scenario.Item(putOn.Worn.Item).Name));
        Signal(putOn);
    }

    /// <summary>
    /// The signal of an item being put on (design §5, §6): the faction it goes to gains a sighting of the holder's company
    /// where it stands, wherever that is, and learns that the holder holds the item. The sighting's searcher is the item.
    /// </summary>
    private void Signal(PutOn putOn)
    {
        var (worn, company) = (putOn.Worn, putOn.Company);
        string faction = Wearing.EffectOf(Scenario.Item(worn.Item))!.SignalTo;
        int i = _beliefs.FindIndex(b => string.Equals(b.Faction, faction, StringComparison.Ordinal));
        _beliefs[i] = _beliefs[i]
            .Learn(new Sighting(faction, worn.Item, company.Id, company.Members, company.Position, Tick, Date))
            .LearnHolder(worn.Item, new HolderBelief(worn.Holder, Tick, Date));
    }
}
