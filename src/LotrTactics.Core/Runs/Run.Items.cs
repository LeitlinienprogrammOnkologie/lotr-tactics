using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>Items and their holders in a run (design §5).</summary>
/// <remarks>
/// Who holds an item is a belief (design §6). A faction knows what its own characters hold when the run starts, and
/// every faction that knows of an item changing hands believes its new holder holds it.
/// </remarks>
public sealed partial class Run
{
    /// <summary>Every time an item changed hands so far, in the order it happened.</summary>
    public IReadOnlyList<ItemTransfer> ItemTransfers => _items.Transfers;

    /// <summary>
    /// The id of the character who holds <paramref name="item"/> now, or who held it last if it has been destroyed
    /// (<see cref="IsDestroyed"/>).
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no item with this id.</exception>
    public string HolderOf(string item) => _items.HolderOf(item);

    /// <summary>Whether <paramref name="item"/> has been destroyed, so that no one holds it.</summary>
    public bool IsDestroyed(string item) => _items.IsDestroyed(item);

    /// <summary>Every item destroyed so far, in the order it happened.</summary>
    public IReadOnlyList<ItemDestruction> ItemDestructions => _items.Destructions;

    /// <summary>Every time an item came back to its maker for the first time so far, in the order it happened.</summary>
    public IReadOnlyList<ItemReturn> ItemReturns => _items.Returns;

    /// <summary>Whether the item <paramref name="condition"/> names is held by a character on its side now. A destroyed item is not.</summary>
    private bool IsHeldBy(HeldByEndCondition condition) => _items.IsHeldOn(condition.Item, condition.Side, _states);

    /// <summary>Writes the closing entry of a run that ended with an item held on one side. Every faction knows it.</summary>
    private void WriteEnd(HeldByEndCondition condition) =>
        Write(
            condition.Template,
            EveryFaction,
            (ChronicleSlots.Holder, Scenario.Character(HolderOf(condition.Item)).Name),
            (ChronicleSlots.Item, Scenario.Item(condition.Item).Name));

    /// <summary>
    /// What <paramref name="faction"/> believes when the run starts: who holds the items the scenario says it believes
    /// in (<see cref="Faction.BelievedHolders"/>), and the items its own characters hold, which it knows whatever the
    /// scenario says.
    /// </summary>
    private FactionBeliefs StartingBeliefs(Faction faction)
    {
        var beliefs = FactionBeliefs.None(faction.Id);
        foreach (var believed in faction.BelievedHolders)
        {
            beliefs = beliefs.LearnHolder(believed.Item, new HolderBelief(believed.Holder, Tick, Date));
        }

        foreach (var item in Scenario.Items.Where(i => faction.Members.Contains(i.Holder, StringComparer.Ordinal)))
        {
            beliefs = beliefs.LearnHolder(item.Id, new HolderBelief(item.Holder, Tick, Date));
        }

        return beliefs;
    }

    /// <summary>
    /// Writes a character dying with an item they were bound to, followed by what a companion took up from them, known to
    /// <paramref name="knowers"/>, who know the item was destroyed, and to the factions of those who travelled with them.
    /// </summary>
    private void Write(BoundKilled killed, List<string> knowers)
    {
        var knownTo = Scenario.InFactionOrder([.. knowers, .. killed.KnownTo]);
        Write(
            Scenario.Templates.BoundKilled!,
            knownTo,
            (ChronicleSlots.Character, Scenario.Character(killed.Change.Character).Name),
            (ChronicleSlots.Item, Scenario.Item(killed.Item).Name));
        foreach (var transfer in killed.Taken)
        {
            Write(transfer, knownTo);
        }
    }

    /// <summary>
    /// Writes an army losing morale with an item its faction was bound to, known to <paramref name="knowers"/>, who know the
    /// item was destroyed, and to the army's faction.
    /// </summary>
    private void Write(BoundMoraleLost lost, List<string> knowers) =>
        Write(
            Scenario.Templates.BoundMoraleLost!,
            Scenario.InFactionOrder([.. knowers, lost.Army.Faction]),
            (ChronicleSlots.Army, lost.Army.Name),
            (ChronicleSlots.Item, Scenario.Item(lost.Item).Name));

    /// <summary>
    /// Writes an item's return to its maker, known as it says. What their faction's armies gain has no entry of its own.
    /// </summary>
    private void Write(ItemReturned returned) =>
        Write(
            Scenario.Templates.ReturnedToMaker!,
            [.. returned.KnownTo],
            (ChronicleSlots.Holder, Scenario.Character(returned.Return.Maker).Name),
            (ChronicleSlots.Item, Scenario.Item(returned.Return.Item).Name));

    /// <summary>Writes an item changing hands, and teaches the factions that know about it who holds the item now.</summary>
    /// <param name="knownTo">The factions that know about it, in the scenario's faction order.</param>
    private void Write(ItemTransfer transfer, List<string> knownTo)
    {
        Write(
            Scenario.Templates.ItemTaken!,
            knownTo,
            (ChronicleSlots.Holder, Scenario.Character(transfer.To).Name),
            (ChronicleSlots.Item, Scenario.Item(transfer.Item).Name),
            (ChronicleSlots.Character, Scenario.Character(transfer.From).Name));

        var belief = new HolderBelief(transfer.To, Tick, Date);
        foreach (string faction in knownTo)
        {
            _beliefs.Teach(faction, beliefs => beliefs.LearnHolder(transfer.Item, belief));
        }
    }
}
