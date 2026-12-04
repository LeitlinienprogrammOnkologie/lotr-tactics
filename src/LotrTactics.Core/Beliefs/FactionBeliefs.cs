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
    private static readonly ImmutableSortedSet<string> NoneDestroyed = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);

    private readonly BeliefsById<PositionBelief> _characters;
    private readonly BeliefsById<PositionBelief> _companies;
    private readonly BeliefsById<HolderBelief> _holders;
    private readonly ImmutableSortedSet<string> _destroyed;
    private readonly BeliefsById<ArmyBelief> _armies;

    private FactionBeliefs(
        string faction,
        BeliefsById<PositionBelief> characters,
        BeliefsById<PositionBelief> companies,
        BeliefsById<HolderBelief> holders,
        ImmutableSortedSet<string> destroyed,
        BeliefsById<ArmyBelief> armies)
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

    /// <inheritdoc cref="Characters"/>
    internal BeliefsById<PositionBelief> OfCharacters => _characters;

    /// <summary>Where the faction believes each company it has learned of is, by company id in ordinal order.</summary>
    public IReadOnlyDictionary<string, PositionBelief> Companies => _companies;

    /// <summary>Who the faction believes holds each item it has learned of, by item id in ordinal order.</summary>
    public IReadOnlyDictionary<string, HolderBelief> Holders => _holders;

    /// <summary>
    /// What the faction believes about each army it has sighted, by army id in ordinal order: the faction it fights for,
    /// where it was and how strong (<see cref="ArmyBelief"/>).
    /// </summary>
    public IReadOnlyDictionary<string, ArmyBelief> Armies => _armies;

    /// <inheritdoc cref="Armies"/>
    internal BeliefsById<ArmyBelief> OfArmies => _armies;

    /// <summary>The beliefs of a faction that has learned nothing yet.</summary>
    public static FactionBeliefs None(string faction)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(faction);
        return new FactionBeliefs(
            faction, BeliefsById<PositionBelief>.None, BeliefsById<PositionBelief>.None, BeliefsById<HolderBelief>.None, NoneDestroyed, BeliefsById<ArmyBelief>.None);
    }

    /// <summary>Where the faction believes <paramref name="character"/> is, or null if it has never learned.</summary>
    public PositionBelief? WhereIs(string character) => _characters.Find(character);

    /// <summary>Who the faction believes holds <paramref name="item"/>, or null if it has never learned.</summary>
    public HolderBelief? WhoHolds(string item) => _holders.Find(item);

    /// <summary>Whether the faction believes <paramref name="item"/> has been destroyed, so that no one holds it.</summary>
    public bool BelievesDestroyed(string item) => _destroyed.Contains(item);

    /// <summary>
    /// These beliefs after learning that <paramref name="item"/> has been destroyed: no one holds it any more, so what the
    /// faction believed about its holder is forgotten.
    /// </summary>
    public FactionBeliefs LearnDestroyed(string item)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(item);
        return new FactionBeliefs(Faction, _characters, _companies, _holders.Without(item), _destroyed.Add(item), _armies);
    }

    /// <summary>
    /// These beliefs after learning that <paramref name="item"/> is held by the character in <paramref name="belief"/>.
    /// What the faction believed about its holder before is replaced.
    /// </summary>
    public FactionBeliefs LearnHolder(string item, HolderBelief belief)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(item);
        ArgumentNullException.ThrowIfNull(belief);
        return new FactionBeliefs(Faction, _characters, _companies, _holders.With(item, belief), _destroyed.Remove(item), _armies);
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
        return new FactionBeliefs(Faction, _characters.With(character, belief), _companies, _holders, _destroyed, _armies);
    }

    /// <summary>Where the faction believes <paramref name="company"/> is, or null if it has never learned.</summary>
    public PositionBelief? WhereIsCompany(string company) => _companies.Find(company);

    /// <summary>What the faction believes about <paramref name="army"/>, or null if it has never sighted it.</summary>
    public ArmyBelief? WhereIsArmy(string army) => _armies.Find(army);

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

        var learner = new Learner(this);
        learner.Learn(sighting);
        return learner.Learned();
    }

    /// <summary>
    /// These beliefs after learning that <paramref name="army"/> is gone from the war, routed or destroyed: what the
    /// faction believed about it is forgotten, so it no longer weighs on the faction's decisions.
    /// </summary>
    public FactionBeliefs LearnGone(string army)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(army);
        return new FactionBeliefs(Faction, _characters, _companies, _holders, _destroyed, _armies.Without(army));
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

        var learner = new Learner(this);

        // Whether it is news matters only to the chronicle's sightings of the day (BeliefList.Learn), and this isn't one.
        learner.Learn(sighting, Scenarios.SightingNews.Default.NewsAgainAfterDays);
        return learner.Learned();
    }

    /// <summary>
    /// Whether <paramref name="sighting"/> tells a faction that believed <paramref name="known"/> something it didn't already
    /// believe: it had never seen the company, or it saw the company last at another place, or on another route or heading
    /// another way, or it has gone <paramref name="newsAgainAfterDays"/> days without seeing it
    /// (<see cref="Scenarios.SightingNews.NewsAgainAfterDays"/>). Seeing a company where it was seen fewer days ago only
    /// renews the belief.
    /// </summary>
    private static bool IsNews(PositionBelief? known, Sighting sighting, int newsAgainAfterDays) =>
        known is null || known.Tick < sighting.Tick - newsAgainAfterDays || !SameWhereabouts(known.Position, sighting.Position);

    /// <summary>
    /// Whether <paramref name="sighting"/> tells a faction that believed <paramref name="known"/> something it didn't already
    /// believe: it had never seen the army, or not on the day before, or it saw the army then at another place, or on another
    /// route or heading another way. Seeing an army where it was yesterday only renews the belief, whatever its strength now.
    /// </summary>
    private static bool IsNews(ArmyBelief? known, ArmySighting sighting) =>
        known is null || known.Tick < sighting.Tick - 1 || !SameWhereabouts(known.Position, sighting.Position);

    /// <summary>
    /// Learns the sightings of a day, all of them its faction's own, starting from what the faction believed
    /// <paramref name="before"/>, so that its beliefs are made anew once for them all.
    /// </summary>
    internal sealed class Learner(FactionBeliefs before)
    {
        private BeliefsById<PositionBelief>.Learning _characters = new(before._characters);
        private BeliefsById<PositionBelief>.Learning _companies = new(before._companies);
        private BeliefsById<ArmyBelief>.Learning _armies = new(before._armies);

        /// <summary>Learns <paramref name="sighting"/>, as <see cref="FactionBeliefs.Learn(Sighting)"/> says.</summary>
        /// <param name="newsAgainAfterDays">How many days unseen make a company that hasn't moved news again.</param>
        /// <returns>
        /// Whether it is news (<see cref="IsNews(PositionBelief?, Sighting, int)"/>). Seeing a company a second time on one day never is.
        /// </returns>
        public bool Learn(Sighting sighting, int newsAgainAfterDays)
        {
            var belief = new PositionBelief(sighting.Position, sighting.Tick, sighting.Date);
            var members = sighting.Members;
            for (int i = 0; i < members.Count; i++)
            {
                _characters.Set(members[i], belief);
            }

            return IsNews(_companies.Set(sighting.Company, belief), sighting, newsAgainAfterDays);
        }

        /// <summary>Learns <paramref name="sighting"/>, as <see cref="FactionBeliefs.Learn(ArmySighting)"/> says.</summary>
        /// <returns>
        /// Whether it is news (<see cref="IsNews(ArmyBelief?, ArmySighting)"/>). Seeing an army a second time on one day never is.
        /// </returns>
        public bool Learn(ArmySighting sighting) =>
            IsNews(_armies.Set(sighting.Army, new ArmyBelief(sighting.ArmyFaction, sighting.Position, sighting.Strength, sighting.Tick, sighting.Date)), sighting);

        /// <summary>What the faction believes after all that.</summary>
        public FactionBeliefs Learned() =>
            new(before.Faction, _characters.Learned(), _companies.Learned(), before._holders, before._destroyed, _armies.Learned());
    }
}
