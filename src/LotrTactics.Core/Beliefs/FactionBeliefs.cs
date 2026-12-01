using System.Collections.Immutable;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// What one faction believes about where characters and companies are, who holds each item, which items have been
/// destroyed, and where the armies it has seen are and how strong (design §6, ADR-0002).
/// Its members share these beliefs. They change only when the faction learns something, such as a sighting or an item
/// changing hands; otherwise they keep their last-known positions and holders while they age. Whatever a faction
/// decides must read these, never the run's true positions or holders. Beliefs are immutable: learning gives new ones.
/// </summary>
public sealed class FactionBeliefs
{
    private static readonly ImmutableSortedDictionary<string, PositionBelief> Nothing =
        ImmutableSortedDictionary.Create<string, PositionBelief>(StringComparer.Ordinal);

    private static readonly ImmutableSortedDictionary<string, HolderBelief> NoHolders =
        ImmutableSortedDictionary.Create<string, HolderBelief>(StringComparer.Ordinal);

    private static readonly ImmutableSortedSet<string> NoneDestroyed = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);

    private static readonly ImmutableSortedDictionary<string, ArmyBelief> NoArmies =
        ImmutableSortedDictionary.Create<string, ArmyBelief>(StringComparer.Ordinal);

    private readonly ImmutableSortedDictionary<string, PositionBelief> _characters;
    private readonly ImmutableSortedDictionary<string, PositionBelief> _companies;
    private readonly ImmutableSortedDictionary<string, HolderBelief> _holders;
    private readonly ImmutableSortedSet<string> _destroyed;
    private readonly ImmutableSortedDictionary<string, ArmyBelief> _armies;

    private FactionBeliefs(
        string faction,
        ImmutableSortedDictionary<string, PositionBelief> characters,
        ImmutableSortedDictionary<string, PositionBelief> companies,
        ImmutableSortedDictionary<string, HolderBelief> holders,
        ImmutableSortedSet<string> destroyed,
        ImmutableSortedDictionary<string, ArmyBelief> armies)
    {
        Faction = faction;
        _characters = characters;
        _companies = companies;
        _holders = holders;
        _destroyed = destroyed;
        _armies = armies;
    }

    /// <summary>The id of the faction that holds these beliefs.</summary>
    public string Faction { get; }

    /// <summary>Where the faction believes each character it has learned of is, by character id in ordinal order.</summary>
    public IReadOnlyDictionary<string, PositionBelief> Characters => _characters;

    /// <summary>Where the faction believes each company it has learned of is, by company id in ordinal order.</summary>
    public IReadOnlyDictionary<string, PositionBelief> Companies => _companies;

    /// <summary>Who the faction believes holds each item it has learned of, by item id in ordinal order.</summary>
    public IReadOnlyDictionary<string, HolderBelief> Holders => _holders;

    /// <summary>
    /// What the faction believes about each army it has sighted, by army id in ordinal order: the faction it fights for,
    /// where it was and how strong (<see cref="ArmyBelief"/>).
    /// </summary>
    public IReadOnlyDictionary<string, ArmyBelief> Armies => _armies;

    /// <summary>The beliefs of a faction that has learned nothing yet.</summary>
    public static FactionBeliefs None(string faction)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(faction);
        return new FactionBeliefs(faction, Nothing, Nothing, NoHolders, NoneDestroyed, NoArmies);
    }

    /// <summary>Where the faction believes <paramref name="character"/> is, or null if it has never learned.</summary>
    public PositionBelief? WhereIs(string character) => _characters.GetValueOrDefault(character);

    /// <summary>Who the faction believes holds <paramref name="item"/>, or null if it has never learned.</summary>
    public HolderBelief? WhoHolds(string item) => _holders.GetValueOrDefault(item);

    /// <summary>Whether the faction believes <paramref name="item"/> has been destroyed, so that no one holds it.</summary>
    public bool BelievesDestroyed(string item) => _destroyed.Contains(item);

    /// <summary>
    /// These beliefs after learning that <paramref name="item"/> has been destroyed: no one holds it any more, so what the
    /// faction believed about its holder is forgotten.
    /// </summary>
    public FactionBeliefs LearnDestroyed(string item)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(item);
        return new FactionBeliefs(Faction, _characters, _companies, _holders.Remove(item), _destroyed.Add(item), _armies);
    }

    /// <summary>
    /// These beliefs after learning that <paramref name="item"/> is held by the character in <paramref name="belief"/>.
    /// What the faction believed about its holder before is replaced.
    /// </summary>
    public FactionBeliefs LearnHolder(string item, HolderBelief belief)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(item);
        ArgumentNullException.ThrowIfNull(belief);
        return new FactionBeliefs(Faction, _characters, _companies, _holders.SetItem(item, belief), _destroyed.Remove(item), _armies);
    }

    /// <summary>
    /// These beliefs after learning, rightly or wrongly, that <paramref name="character"/> is where
    /// <paramref name="belief"/> says, as an anchor can plant it (design §4). What the faction believed about where they
    /// are before is replaced; what it believes about their company is not.
    /// </summary>
    public FactionBeliefs LearnPosition(string character, PositionBelief belief)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(character);
        ArgumentNullException.ThrowIfNull(belief);
        return new FactionBeliefs(Faction, _characters.SetItem(character, belief), _companies, _holders, _destroyed, _armies);
    }

    /// <summary>Where the faction believes <paramref name="company"/> is, or null if it has never learned.</summary>
    public PositionBelief? WhereIsCompany(string company) => _companies.GetValueOrDefault(company);

    /// <summary>
    /// Whether <paramref name="sighting"/> tells the faction something it didn't already believe: it had never seen the
    /// company, or not on the day before, or it saw the company then at another place, or on another route or heading
    /// another way. Seeing a company where it was yesterday only renews the belief.
    /// </summary>
    public bool IsNews(Sighting sighting)
    {
        ArgumentNullException.ThrowIfNull(sighting);
        return WhereIsCompany(sighting.Company) is not { } known
            || known.Tick < sighting.Tick - 1
            || !SameWhereabouts(known.Position, sighting.Position);
    }

    /// <summary>What the faction believes about <paramref name="army"/>, or null if it has never sighted it.</summary>
    public ArmyBelief? WhereIsArmy(string army) => _armies.GetValueOrDefault(army);

    /// <summary>
    /// Whether <paramref name="sighting"/> tells the faction something it didn't already believe: it had never seen the
    /// army, or not on the day before, or it saw the army then at another place, or on another route or heading another
    /// way. Seeing an army where it was yesterday only renews the belief, whatever its strength now.
    /// </summary>
    public bool IsNews(ArmySighting sighting)
    {
        ArgumentNullException.ThrowIfNull(sighting);
        return WhereIsArmy(sighting.Army) is not { } known
            || known.Tick < sighting.Tick - 1
            || !SameWhereabouts(known.Position, sighting.Position);
    }

    /// <summary>
    /// These beliefs after learning <paramref name="sighting"/>: the army was where it was seen on the sighting's tick,
    /// as strong as it was seen. What the faction believed about it before is replaced.
    /// </summary>
    /// <exception cref="ArgumentException">The sighting belongs to another faction.</exception>
    public FactionBeliefs Learn(ArmySighting sighting)
    {
        ArgumentNullException.ThrowIfNull(sighting);
        if (!string.Equals(sighting.Faction, Faction, StringComparison.Ordinal))
        {
            throw new ArgumentException($"A sighting for the faction '{sighting.Faction}' cannot change the beliefs of '{Faction}'.", nameof(sighting));
        }

        var belief = new ArmyBelief(sighting.ArmyFaction, sighting.Position, sighting.Strength, sighting.Tick, sighting.Date);
        return new FactionBeliefs(Faction, _characters, _companies, _holders, _destroyed, _armies.SetItem(sighting.Army, belief));
    }

    /// <summary>
    /// These beliefs after learning that <paramref name="army"/> is gone from the war, routed or destroyed: what the
    /// faction believed about it is forgotten, so it no longer weighs on the faction's decisions.
    /// </summary>
    public FactionBeliefs LearnGone(string army)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(army);
        return new FactionBeliefs(Faction, _characters, _companies, _holders, _destroyed, _armies.Remove(army));
    }

    /// <summary>Whether the same place, or the same route heading the same way.</summary>
    private static bool SameWhereabouts(Position a, Position b) =>
        (a, b) switch
        {
            (AtPlace x, AtPlace y) => string.Equals(x.Place, y.Place, StringComparison.Ordinal),
            (OnRoute x, OnRoute y) => string.Equals(x.Route, y.Route, StringComparison.Ordinal) && string.Equals(x.To, y.To, StringComparison.Ordinal),
            _ => false,
        };

    /// <summary>
    /// These beliefs after learning <paramref name="sighting"/>: the company, and each character in it, was where it was
    /// seen on the sighting's tick. What the faction believed about them before is replaced.
    /// </summary>
    /// <exception cref="ArgumentException">The sighting belongs to another faction.</exception>
    public FactionBeliefs Learn(Sighting sighting)
    {
        ArgumentNullException.ThrowIfNull(sighting);
        if (!string.Equals(sighting.Faction, Faction, StringComparison.Ordinal))
        {
            throw new ArgumentException($"A sighting for the faction '{sighting.Faction}' cannot change the beliefs of '{Faction}'.", nameof(sighting));
        }

        var belief = new PositionBelief(sighting.Position, sighting.Tick, sighting.Date);
        return new FactionBeliefs(
            Faction,
            _characters.SetItems(sighting.Members.Select(member => KeyValuePair.Create(member, belief))),
            _companies.SetItem(sighting.Company, belief),
            _holders,
            _destroyed,
            _armies);
    }
}
