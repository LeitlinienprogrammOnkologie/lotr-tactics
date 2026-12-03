using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Who holds each item in a run (design §5), and the two ways any item changes hands: <see cref="HandOver"/>, which a
/// holder who has claimed the item refuses, and <see cref="Take"/>, by force, which a claim does not stop. Every item
/// starts with the holder the scenario gives it. Whatever passes an item on (captors taking it, an anchor, later the
/// lure of an item) goes through one of them, so claims and the record of transfers are kept in one place. An anchor can
/// also destroy an item (<see cref="Destroy"/>), after which no one holds it. An item that comes back to its maker is
/// recorded once (<see cref="Return"/>).
/// </summary>
internal sealed class ItemHolders
{
    private readonly Scenario _scenario;
    private readonly Dictionary<string, string> _holders = new(StringComparer.Ordinal);
    private readonly List<ItemTransfer> _transfers = [];
    private readonly List<ItemClaim> _claims = [];
    private readonly HashSet<string> _claimed = new(StringComparer.Ordinal);
    private readonly List<ItemDestruction> _destructions = [];
    private readonly List<ItemWorn> _wearings = [];
    private readonly List<ItemReturn> _returns = [];

    public ItemHolders(Scenario scenario)
    {
        _scenario = scenario;
        foreach (var item in scenario.Items)
        {
            _holders.Add(item.Id, item.Holder);
        }
    }

    /// <summary>Who holds an item, in the scenario's order of items, whether it is destroyed or not.</summary>
    public IEnumerable<string> Holders => _holders.Values;

    /// <summary>Every transfer so far, in the order they happened.</summary>
    public IReadOnlyList<ItemTransfer> Transfers => _transfers;

    /// <summary>Every claim so far, in the order they happened.</summary>
    public IReadOnlyList<ItemClaim> Claims => _claims;

    /// <summary>Whether the holder of <paramref name="item"/> has claimed it. A claim lapses when the item changes hands.</summary>
    public bool IsClaimed(string item) => _claimed.Contains(item);

    /// <summary>The holder of <paramref name="item"/> claims it on <paramref name="tick"/> (design §5).</summary>
    /// <returns>The claim, or null if the holder has claimed it already.</returns>
    public ItemClaim? Claim(string item, int tick)
    {
        if (!_claimed.Add(item))
        {
            return null;
        }

        var claim = new ItemClaim(tick, item, HolderOf(item));
        _claims.Add(claim);
        return claim;
    }

    /// <summary>Every item destroyed so far, in the order it happened.</summary>
    public IReadOnlyList<ItemDestruction> Destructions => _destructions;

    /// <summary>Every time a holder put on an item they can wear so far, in the order it happened.</summary>
    public IReadOnlyList<ItemWorn> Wearings => _wearings;

    /// <summary>
    /// The holder of <paramref name="item"/> puts it on on <paramref name="tick"/>, and wears it for the rest of that day
    /// (design §5).
    /// </summary>
    /// <returns>The use, or null if the holder wears it already.</returns>
    public ItemWorn? Wear(string item, int tick)
    {
        if (IsWorn(item, tick))
        {
            return null;
        }

        var worn = new ItemWorn(tick, item, HolderOf(item));
        _wearings.Add(worn);
        return worn;
    }

    /// <summary>Whether the holder of <paramref name="item"/> has put it on on <paramref name="tick"/>, and still holds it.</summary>
    public bool IsWorn(string item, int tick) =>
        _wearings.Exists(w => w.Tick == tick && string.Equals(w.Item, item, StringComparison.Ordinal)
            && string.Equals(w.Holder, HolderOf(item), StringComparison.Ordinal));

    /// <summary>Every time an item came back to its maker for the first time so far, in the order it happened.</summary>
    public IReadOnlyList<ItemReturn> Returns => _returns;

    /// <summary>
    /// Whether <paramref name="item"/> has come back to <paramref name="maker"/>: they hold it now, and it passed to them
    /// during the run, so that they have not simply held it since the start.
    /// </summary>
    public bool HasComeBackTo(string item, string maker) =>
        IsHeldBy(item, maker)
        && _transfers.Exists(t => string.Equals(t.Item, item, StringComparison.Ordinal) && string.Equals(t.To, maker, StringComparison.Ordinal));

    /// <summary><paramref name="item"/>, held by its maker, has come back to them on <paramref name="tick"/> (design §5).</summary>
    /// <returns>The return, or null if it had come back to them before.</returns>
    public ItemReturn? Return(string item, int tick)
    {
        if (_returns.Exists(r => string.Equals(r.Item, item, StringComparison.Ordinal)))
        {
            return null;
        }

        var comesBack = new ItemReturn(tick, item, HolderOf(item));
        _returns.Add(comesBack);
        return comesBack;
    }

    /// <summary>
    /// The id of the character who holds <paramref name="item"/> now, or who held it last if it has been destroyed
    /// (<see cref="IsDestroyed"/>).
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no item with this id.</exception>
    public string HolderOf(string item) =>
        _holders.TryGetValue(item, out string? holder) ? holder : throw new KeyNotFoundException($"The scenario has no item '{item}'.");

    /// <summary>Whether <paramref name="item"/> has been destroyed: no one holds it, and it never changes hands again.</summary>
    public bool IsDestroyed(string item) => _destructions.Exists(d => string.Equals(d.Item, item, StringComparison.Ordinal));

    /// <summary>Whether <paramref name="character"/> holds <paramref name="item"/> now. A destroyed item is held by no one.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no item with this id.</exception>
    public bool IsHeldBy(string item, string character) =>
        string.Equals(HolderOf(item), character, StringComparison.Ordinal) && !IsDestroyed(item);

    /// <summary>
    /// Whether <paramref name="item"/> is held by a character on <paramref name="side"/> now, the side they are on as
    /// <paramref name="states"/> stand. A destroyed item is not.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no item with this id.</exception>
    public bool IsHeldOn(string item, Side side, CharacterStates states) => states.SideOf(HolderOf(item)) == side && !IsDestroyed(item);

    /// <summary>The ids of the items <paramref name="character"/> holds now, in the scenario's order. Destroyed items are held by no one.</summary>
    public List<string> HeldBy(string character) => _scenario.Items.Select(i => i.Id).Where(i => IsHeldBy(i, character)).ToList();

    /// <summary>
    /// <paramref name="item"/> is destroyed on <paramref name="tick"/> (design §4). Like a hand-over, the holder refuses if
    /// they have claimed it, unless it is done <paramref name="byForce"/>. An item with restricted destruction
    /// (<see cref="RestrictedDestruction"/>) can be destroyed only at its place, by force or not: its holder's company
    /// stands there, whatever state they are in. On a route they are at no place, and a killed holder is nowhere.
    /// </summary>
    /// <param name="companies">The companies as they stand.</param>
    /// <returns>
    /// The destruction, or null if the item has been destroyed already, the holder refuses, or it is not where it can be
    /// destroyed.
    /// </returns>
    public ItemDestruction? Destroy(string item, int tick, bool byForce, CompanyList companies)
    {
        if (IsDestroyed(item) || (IsClaimed(item) && !byForce) || !IsWhereItCanBeDestroyed(item, companies))
        {
            return null;
        }

        var destruction = new ItemDestruction(tick, item, HolderOf(item));
        _destructions.Add(destruction);
        _claimed.Remove(item);
        return destruction;
    }

    private bool IsWhereItCanBeDestroyed(string item, CompanyList companies) =>
        _scenario.Item(item).Effects.OfType<RestrictedDestruction>()
            .All(r => companies.CompanyOf(HolderOf(item))?.Position == new AtPlace(r.Place));

    /// <summary>
    /// The holder of <paramref name="item"/> hands it to <paramref name="to"/> on <paramref name="tick"/> of their own
    /// accord, unless they have claimed it: then they refuse, and keep it.
    /// </summary>
    /// <returns>
    /// The transfer, or null if the holder refuses (<see cref="IsClaimed"/>), <paramref name="to"/> holds it already or it
    /// has been destroyed.
    /// </returns>
    public ItemTransfer? HandOver(string item, string to, int tick) => IsClaimed(item) ? null : Transfer(item, to, tick);

    /// <summary>
    /// <paramref name="by"/> takes <paramref name="item"/> from its holder by force on <paramref name="tick"/>. A claim
    /// does not stop it, and lapses: the new holder has not claimed the item.
    /// </summary>
    /// <returns>The transfer, or null if <paramref name="by"/> holds it already or it has been destroyed.</returns>
    public ItemTransfer? Take(string item, string by, int tick) => Transfer(item, by, tick);

    private ItemTransfer? Transfer(string item, string to, int tick)
    {
        string from = HolderOf(item);
        if (string.Equals(from, to, StringComparison.Ordinal) || IsDestroyed(item))
        {
            return null;
        }

        var transfer = new ItemTransfer(tick, item, from, to);
        _holders[item] = to;
        _claimed.Remove(item);
        _transfers.Add(transfer);
        return transfer;
    }

    /// <summary>
    /// When <paramref name="change"/> subdued or killed a character, the winning side takes what they carried by force
    /// (<see cref="Take"/>), even what they had claimed: each of their items passes to the first member of the company
    /// that overcame them (<see cref="StateChange.By"/>), in its order, who acts and is on a side hostile to theirs. If
    /// that company has no such member left, such as when its own characters were overcome in the same encounter, a
    /// killed character's items are taken up by the first of <paramref name="companions"/>, in their order, who acts and
    /// is not on a side hostile to theirs, so nothing is left lying on the body. Otherwise the items stay with their
    /// holder: a subdued holder keeps them in captivity, and a killed one with no companion left keeps them for good.
    /// </summary>
    /// <param name="companions">The members of the company the character was in before the change.</param>
    /// <param name="companies">The companies as they stand once the change is applied.</param>
    /// <returns>The transfers, in the scenario's order of items.</returns>
    public List<ItemTransfer> TakeFrom(
        StateChange change, IReadOnlyList<string> companions, CompanyList companies, CharacterStates states, int tick)
    {
        if (change.To is not (CharacterState.Subdued or CharacterState.Killed))
        {
            return [];
        }

        var side = states.SideOf(change.Character);
        string? taker = change.By is { } by && companies.WithId(by) is { } winners
            ? winners.Members.FirstOrDefault(m => states.Acts(m) && states.AreHostile(states.SideOf(m), side))
            : null;
        if (taker is null && change.To == CharacterState.Killed)
        {
            taker = companions.FirstOrDefault(
                m => !string.Equals(m, change.Character, StringComparison.Ordinal) && states.Acts(m) && !states.AreHostile(states.SideOf(m), side));
        }

        return taker is null ? [] : HeldBy(change.Character).Select(item => Take(item, taker, tick)!).ToList();
    }
}
