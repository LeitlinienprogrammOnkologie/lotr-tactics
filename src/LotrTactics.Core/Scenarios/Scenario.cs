using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Verdicts;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The data a run starts from (design §2): the calendar and start date, the map, the characters and the companies
/// they start in, the factions and their dispositions, the chronicle templates, the end conditions, the anchors and the
/// fate budget. The engine
/// adds nothing of its own (ADR-0005). Factions are listed in the scenario's order, which is the order chronicle entries
/// name them in.
/// </summary>
public sealed record Scenario(
    string Name,
    Calendar Calendar,
    CalendarDate Start,
    ScenarioTemplates Templates,
    IReadOnlyList<EndCondition> EndConditions,
    Map Map,
    IReadOnlyList<Character> Characters,
    IReadOnlyList<Company> Companies,
    IReadOnlyList<Faction> Factions)
{
    /// <summary>What the scenario lists, by id: not part of its data, but made from it the first time something is looked for.</summary>
    private ScenarioIndex.Memo _index;

    /// <summary>
    /// The sides the scenario declares, in declaration order, and which are hostile to which when a run starts
    /// (spec "Sides and hostility"). Every scenario declares its own; there are no default sides.
    /// </summary>
    public Sides Sides { get; init; } = Sides.None;

    /// <summary>The canonical events that may happen in a run (design §4), in the order each tick considers them.</summary>
    public IReadOnlyList<Anchor> Anchors { get; init; } = [];

    /// <summary>The fate budget and what placements cost (design §3).</summary>
    public FateRules Fate { get; init; } = FateRules.None;

    /// <summary>The items characters hold (design §5), and who holds each when a run starts.</summary>
    public IReadOnlyList<Item> Items { get; init; } = [];

    /// <summary>What decides the war for a side (design §10), in the order each day checks them. None by default.</summary>
    public IReadOnlyList<VerdictCondition> Verdicts { get; init; } = [];

    /// <summary>The ending rule's lengths and closing entries (design §10). The end conditions add to it.</summary>
    public EndingRule EndingRule { get; init; } = EndingRule.Default;

    /// <summary>
    /// How far along the routes from a place, in travel days, a company there sees, and is seen from (design §9). With
    /// 0, a company sees only the companies at its own place or on its own route.
    /// </summary>
    public decimal DetectionReach { get; init; }

    /// <summary>Which of the sightings of companies the chronicle writes (design §9, §11, §16). All that are news by default.</summary>
    public SightingNews SightingNews { get; init; } = SightingNews.Default;

    /// <summary>How every contest in a run is settled: the logistic curve and its steepness (design §9, §16).</summary>
    public ContestCurve ContestCurve { get; init; } = ContestCurve.Default;

    /// <summary>The tuning values for armies and battles (design §9, §16).</summary>
    public BattleRules Battles { get; init; } = BattleRules.Default;

    /// <summary>The tuning values for swaying factions (design §5, §8, §16).</summary>
    public SwayRules Sway { get; init; } = SwayRules.Default;

    /// <summary>
    /// What the scenario says about places on its map beyond the shared map: their owners when a run starts and their
    /// fortifications (design §5, §13). Each place is listed at most once; one left out has no owner and no fortifications.
    /// </summary>
    public IReadOnlyList<ScenarioPlace> Places { get; init; } = [];

    /// <summary>The armies the scenario fields (design §5), where each stands when a run starts.</summary>
    public IReadOnlyList<Army> Armies { get; init; } = [];

    /// <summary>The incidents companies can meet, and how often they happen (design §4.1). None by default.</summary>
    public IncidentRules Incidents { get; init; } = IncidentRules.None;

    /// <summary>
    /// Every army the scenario can field in a run: <see cref="Armies"/>, then those anchors add
    /// (<see cref="Anchors.AddArmy"/>), in anchor order.
    /// </summary>
    internal IEnumerable<Army> FieldedArmies => Fielded(Armies, Anchors);

    /// <summary><paramref name="armies"/>, then those <paramref name="anchors"/> add, in anchor order.</summary>
    internal static IEnumerable<Army> Fielded(IEnumerable<Army> armies, IEnumerable<Anchor> anchors) =>
        armies.Concat(anchors.SelectMany(a => a.Effects.OfType<AddArmy>().Select(add => add.Army)));

    /// <summary>
    /// The army with id <paramref name="id"/> as the scenario fields it: one of <see cref="Armies"/>, or one an anchor
    /// adds (<see cref="Anchors.AddArmy"/>). Army ids are unique among both.
    /// </summary>
    /// <exception cref="KeyNotFoundException">Neither the scenario nor any anchor fields an army with this id.</exception>
    internal Army FieldedArmy(string id) =>
        FieldedArmyOrNull(id) ?? throw new KeyNotFoundException($"The scenario fields no army '{id}'.");

    /// <summary>The army with id <paramref name="id"/> as the scenario fields it, as <see cref="FieldedArmy"/>, or null if it fields none.</summary>
    internal Army? FieldedArmyOrNull(string id) =>
        _index.Of(this).FieldedArmy(id);

    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Faction Faction(string id) =>
        _index.Of(this).IndexOfFaction(id) is var i and >= 0
            ? Factions[i]
            : throw new KeyNotFoundException($"The scenario has no faction '{id}'.");

    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public Character Character(string id) =>
        _index.Of(this).Character(id) ?? throw new KeyNotFoundException($"The scenario has no character '{id}'.");

    /// <exception cref="KeyNotFoundException">The scenario has no item with this id.</exception>
    public Item Item(string id) =>
        _index.Of(this).Item(id) ?? throw new KeyNotFoundException($"The scenario has no item '{id}'.");

    /// <summary>How strongly <paramref name="place"/> is built for defence: 0 for an open place (design §5).</summary>
    public int FortificationsOf(string place) => _index.Of(this).Place(place)?.Fortifications ?? 0;

    /// <summary>
    /// What <paramref name="place"/>'s fortifications divide its garrison's harm by: 1 plus the fortifications factor
    /// (<see cref="BattleRules.FortificationsFactor"/>) times its fortifications, so 1 at an open place.
    /// </summary>
    internal double ProtectionAt(string place) => 1 + (Battles.FortificationsFactor * FortificationsOf(place));

    /// <summary>The ids in <paramref name="characters"/>, each once, in the scenario's order of characters.</summary>
    internal List<string> InCharacterOrder(IEnumerable<string> characters) =>
        [.. characters.Select(IndexOfCharacter).Distinct().Order().Select(i => Characters[i].Id)];

    /// <summary>Where the scenario lists <paramref name="character"/>, or -1 if it has no such character.</summary>
    internal int IndexOfCharacter(string character) => _index.Of(this).IndexOfCharacter(character);

    /// <summary>How <paramref name="character"/>, one of the scenario's, weighs routes without hunters near them.</summary>
    internal RouteWeights RouteWeightsOf(string character)
    {
        var index = _index.Of(this);
        return index.RouteWeightsOf(index.IndexOfCharacter(character));
    }

    /// <summary>The id of the faction <paramref name="character"/> is in, or null if they are factionless.</summary>
    public string? FactionOf(string character) => _index.Of(this).FactionOf(character)?.Id;

    public bool HasFaction(string id) => IndexOfFaction(id) >= 0;

    /// <summary>Where the scenario lists the faction with the id <paramref name="id"/>, or -1 if it has none.</summary>
    internal int IndexOfFaction(string id) => _index.Of(this).IndexOfFaction(id);

    /// <summary>
    /// The ids in <paramref name="factions"/>, each once, in the scenario's faction order: the order chronicle entries
    /// name the factions that know about them in.
    /// </summary>
    internal List<string> InFactionOrder(IEnumerable<string> factions)
    {
        var index = _index.Of(this);
        var ordered = new List<int>();
        foreach (string faction in factions)
        {
            // Each takes its place among the few already there, if it is one of the scenario's and not there yet.
            int listedAt = index.IndexOfFaction(faction);
            int at = ordered.Count;
            while (at > 0 && ordered[at - 1] > listedAt)
            {
                at--;
            }

            if (listedAt >= 0 && (at == 0 || ordered[at - 1] != listedAt))
            {
                ordered.Insert(at, listedAt);
            }
        }

        return ordered.ConvertAll(i => Factions[i].Id);
    }

    /// <summary>
    /// The side <paramref name="character"/> starts on: their faction's, from its dispositions, or for a factionless
    /// character, from their own. What happens in a run can change it: their faction's disposition can move, and a corrupted
    /// character switches side.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public Side SideOf(string character)
    {
        var faction = _index.Of(this).FactionOf(character);
        return Sides.SideAt(faction?.Dispositions ?? Character(character).Dispositions);
    }

    /// <summary>
    /// The side <paramref name="faction"/> starts a run on, from its dispositions (<see cref="Sides.SideAt"/>). A run keeps
    /// the side it is on now (<c>Run.SideOfFaction</c>).
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Side StartingSideOf(string faction) => Sides.SideAt(Faction(faction).Dispositions);
}

/// <summary>The chronicle templates for events that belong to the scenario as a whole.</summary>
/// <param name="Start">The run's opening entry. Slot: <c>{date}</c>.</param>
/// <param name="Departure">
/// A company setting out along a route. Slots: <c>{date}</c>, <c>{company}</c>, <c>{from}</c> and <c>{to}</c>.
/// Required when the scenario has companies.
/// </param>
/// <param name="Arrival">
/// A company arriving at the place at the end of a route. Slots: <c>{date}</c>, <c>{company}</c> and <c>{place}</c>.
/// Required when the scenario has companies.
/// </param>
/// <param name="SightingAtPlace">
/// A company sighting another at a place. Slots: <c>{date}</c>, <c>{searcher}</c>, <c>{company}</c> and <c>{place}</c>.
/// Required when the scenario has factions.
/// </param>
/// <param name="SightingOnRoute">
/// A company sighting another on a route. Slots: <c>{date}</c>, <c>{searcher}</c>, <c>{company}</c>, and <c>{from}</c>
/// and <c>{to}</c> for where the sighted company was coming from and making for. Required when the scenario has factions.
/// </param>
public sealed record ScenarioTemplates(
    ChronicleTemplate Start,
    ChronicleTemplate? Departure = null,
    ChronicleTemplate? Arrival = null,
    ChronicleTemplate? SightingAtPlace = null,
    ChronicleTemplate? SightingOnRoute = null)
{
    /// <summary>
    /// An encounter at a place (design §9). Slots: <c>{date}</c>, <c>{searcher}</c> for the company that spotted the
    /// other, <c>{company}</c> for the company it spotted, and <c>{place}</c>. Required when a character is on a side.
    /// </summary>
    public ChronicleTemplate? EncounterAtPlace { get; init; }

    /// <summary>
    /// An encounter on a route. Slots: <c>{date}</c>, <c>{searcher}</c>, <c>{company}</c>, and <c>{from}</c> and
    /// <c>{to}</c> for where the spotted company was coming from and making for. Required when a character is on a side.
    /// </summary>
    public ChronicleTemplate? EncounterOnRoute { get; init; }

    /// <summary>
    /// A character becoming subdued. Slots: <c>{date}</c>, <c>{character}</c> and <c>{company}</c>, the company that
    /// holds them now. Required when a character is on a side.
    /// </summary>
    public ChronicleTemplate? Subdued { get; init; }

    /// <summary>
    /// A character being killed. Slots: <c>{date}</c>, <c>{character}</c> and <c>{company}</c>, the company that killed
    /// them. Required when a character is on a side.
    /// </summary>
    public ChronicleTemplate? Killed { get; init; }

    /// <summary>
    /// A subdued character escaping, and so becoming active again. Slots: <c>{date}</c>, <c>{character}</c> and
    /// <c>{company}</c>, the company that held them. Required when a character is on a side.
    /// </summary>
    public ChronicleTemplate? Escape { get; init; }

    /// <summary>
    /// An item changing hands. Slots: <c>{date}</c>, <c>{holder}</c> for its new holder, <c>{item}</c>, and
    /// <c>{character}</c> for the character it was taken from. Required when the scenario has items.
    /// </summary>
    public ChronicleTemplate? ItemTaken { get; init; }

    /// <summary>
    /// A character's will failing, so that they become corrupted and switch side (design §5). Slots: <c>{date}</c> and
    /// <c>{character}</c>. Required when a character's will can run out: an item drains or claims, or a will starts spent.
    /// </summary>
    public ChronicleTemplate? Corrupted { get; init; }

    /// <summary>
    /// A holder claiming an item, which they will not give up from then on (design §5). Slots: <c>{date}</c>,
    /// <c>{holder}</c> and <c>{item}</c>. Required when an item has a claim effect.
    /// </summary>
    public ChronicleTemplate? Claim { get; init; }

    /// <summary>
    /// A holder putting on an item they can wear (design §5). Slots: <c>{date}</c>, <c>{holder}</c> and <c>{item}</c>.
    /// Required when an item has a worn effect.
    /// </summary>
    public ChronicleTemplate? Worn { get; init; }

    /// <summary>
    /// A character in the grip of an item's lure trying to take it from a companion who holds it (design §5). Slots:
    /// <c>{date}</c>, <c>{character}</c> for who tries, <c>{item}</c> and <c>{holder}</c>. If they succeed, the entry for
    /// the item changing hands follows. Required when an item has a lure effect.
    /// </summary>
    public ChronicleTemplate? LureAttempt { get; init; }

    /// <summary>
    /// A character giving up (design §5). Slots: <c>{date}</c> and <c>{character}</c>. Required when an anchor can make a
    /// character give up, or a hope can run out.
    /// </summary>
    public ChronicleTemplate? GaveUp { get; init; }

    /// <summary>
    /// A corrupted character redeemed, or one who gave up finding hope again: active again, for their faction's side as it is
    /// then.
    /// Slots: <c>{date}</c> and <c>{character}</c>. Required when an anchor can make a character active.
    /// </summary>
    public ChronicleTemplate? Restored { get; init; }

    /// <summary>
    /// A dominated character going free (design §5): their dominator is no longer at their place at the end of a day, or
    /// an anchor makes them active. Slots: <c>{date}</c>, <c>{character}</c> and <c>{dominator}</c>, the character who
    /// held them. Required when a character starts dominated.
    /// </summary>
    public ChronicleTemplate? DominationEnds { get; init; }

    /// <summary>
    /// An anchor's effect skipped because it could no longer apply when the anchor fired (<see cref="Anchors.SkippedEffect"/>).
    /// Slots: <c>{date}</c>, <c>{anchor}</c> for the anchor's name and <c>{subject}</c> for the name of the character or
    /// item the effect could not apply to: a character, an item or an army. Required when an anchor has effects.
    /// </summary>
    public ChronicleTemplate? EffectSkipped { get; init; }

    /// <summary>
    /// An army an anchor adds (<see cref="Anchors.AddArmy"/>) appearing at its place. Slots: <c>{date}</c>, <c>{army}</c>
    /// and <c>{place}</c>. Required when an anchor can add an army.
    /// </summary>
    public ChronicleTemplate? ArmyAppears { get; init; }

    /// <summary>
    /// An army an anchor removes (<see cref="Anchors.RemoveArmy"/>) leaving the run. Slots: <c>{date}</c> and
    /// <c>{army}</c>. Required when an anchor can remove an army.
    /// </summary>
    public ChronicleTemplate? ArmyRemoved { get; init; }

    /// <summary>
    /// An army marching off from a place along a route. Slots: <c>{date}</c>, <c>{army}</c>, <c>{from}</c> and
    /// <c>{to}</c>. Required when the scenario has armies.
    /// </summary>
    public ChronicleTemplate? ArmyDeparture { get; init; }

    /// <summary>
    /// An army arriving at the place at the end of a route. Slots: <c>{date}</c>, <c>{army}</c> and <c>{place}</c>.
    /// Required when the scenario has armies.
    /// </summary>
    public ChronicleTemplate? ArmyArrival { get; init; }

    /// <summary>
    /// An army going on without a leader, its leader having been killed, subdued, given up or switched side. Slots:
    /// <c>{date}</c>, <c>{army}</c> and <c>{character}</c> for the leader. Required when an army, of the scenario's or one
    /// an anchor adds, has a leader.
    /// </summary>
    public ChronicleTemplate? ArmyLeaderless { get; init; }

    /// <summary>
    /// A faction's leader succeeded, once they were killed or left for good, by the next character in its line of
    /// succession who is alive and hasn't left for good (design §5). Slots: <c>{date}</c>, <c>{faction}</c> and
    /// <c>{character}</c> for the new leader. Required when a faction has a leader.
    /// </summary>
    public ChronicleTemplate? Succession { get; init; }

    /// <summary>
    /// Armies of hostile sides joining battle at a place (design §9). Slots: <c>{date}</c> and <c>{place}</c>. Required
    /// when the scenario has armies.
    /// </summary>
    public ChronicleTemplate? BattleBegins { get; init; }

    /// <summary>
    /// A battle beginning at a place with fortifications above zero, which makes it a siege (design §9); it takes the
    /// place of <see cref="BattleBegins"/>. Slots: <c>{date}</c> and <c>{place}</c>. Required when the scenario has
    /// armies and a fortified place.
    /// </summary>
    public ChronicleTemplate? SiegeBegins { get; init; }

    /// <summary>
    /// A battle ending, once no two hostile sides have armies left at the place. Slots: <c>{date}</c>, <c>{place}</c>,
    /// <c>{days}</c> for the rounds fought, and <c>{losses:</c> and a side's id <c>}</c>, such as <c>{losses:west}</c>, for
    /// the troops that side lost in it, one for each declared side. Required when the scenario has armies.
    /// </summary>
    public ChronicleTemplate? BattleEnds { get; init; }

    /// <summary>
    /// An army brought to zero strength in a battle, and so gone from the run. Slots: <c>{date}</c>, <c>{army}</c> and
    /// <c>{place}</c>. Required when the scenario has armies.
    /// </summary>
    public ChronicleTemplate? ArmyDestroyed { get; init; }

    /// <summary>
    /// An army whose morale broke in a battle leaving it along a route (design §9). Slots: <c>{date}</c>, <c>{army}</c>,
    /// <c>{from}</c> for the battle's place and <c>{to}</c> for the place it retreats to. Required when the scenario has
    /// armies.
    /// </summary>
    public ChronicleTemplate? ArmyRetreats { get; init; }

    /// <summary>
    /// An army whose morale broke in a battle with nowhere to retreat to, or fell below the rout threshold, routing and so
    /// gone from the run (design §9). Slots: <c>{date}</c>, <c>{army}</c> and <c>{place}</c>. Required when the scenario
    /// has armies.
    /// </summary>
    public ChronicleTemplate? ArmyRouts { get; init; }

    /// <summary>
    /// A character killed at a battle or in an overrun (design §9). Slots: <c>{date}</c>, <c>{character}</c>,
    /// <c>{army}</c> for the first of the enemy's armies at the place, and <c>{place}</c>. Required when the scenario has
    /// armies and characters on sides.
    /// </summary>
    public ChronicleTemplate? KilledInBattle { get; init; }

    /// <summary>
    /// A character taken alive at a battle or in an overrun, and so subdued (design §9). Slots: <c>{date}</c>,
    /// <c>{character}</c>, <c>{army}</c> for the enemy's army that took them, and <c>{place}</c>. Required when the
    /// scenario has armies and characters on sides.
    /// </summary>
    public ChronicleTemplate? TakenInBattle { get; init; }

    /// <summary>
    /// A company or army sighting a hostile army at a place. Slots: <c>{date}</c>, <c>{searcher}</c> for the name of the
    /// company or army that saw it, <c>{army}</c>, <c>{strength}</c> and <c>{place}</c>. Required when the scenario has
    /// armies.
    /// </summary>
    public ChronicleTemplate? ArmySightingAtPlace { get; init; }

    /// <summary>
    /// A company or army sighting a hostile army on a route. Slots: <c>{date}</c>, <c>{searcher}</c>, <c>{army}</c>,
    /// <c>{strength}</c>, and <c>{from}</c> and <c>{to}</c> for where the army was coming from and marching for. Required
    /// when the scenario has armies.
    /// </summary>
    public ChronicleTemplate? ArmySightingOnRoute { get; init; }

    /// <summary>
    /// A place passing to another faction at the end of a tick, because no army of its owner's side stands there and
    /// one of that faction's does (design §5, §9). Slots: <c>{date}</c>, <c>{place}</c>, <c>{faction}</c> for the
    /// place's new owner and <c>{army}</c> for the army that took it. Required when the scenario has armies.
    /// </summary>
    public ChronicleTemplate? PlaceCaptured { get; init; }

    /// <summary>
    /// A faction joining a side, its disposition toward it having reached +60 (design §5), by the id of the side it joins:
    /// each side's own template (<c>sides[].templates.joins</c>). Slots: <c>{date}</c> and <c>{faction}</c>. Its entry's
    /// kind is <c>joins:</c> and the side's id, such as <c>joins:west</c>. Every side has one when the scenario can move
    /// a disposition, and none has one otherwise.
    /// </summary>
    public IReadOnlyDictionary<string, ChronicleTemplate> Joins { get; init; } = new Dictionary<string, ChronicleTemplate>(StringComparer.Ordinal);

    /// <summary>
    /// A faction on a side falling back to neutral, its disposition having come back inside ±30 (design §5). Slots:
    /// <c>{date}</c> and <c>{faction}</c>. Required when the scenario can move a disposition.
    /// </summary>
    public ChronicleTemplate? FallsBackToNeutral { get; init; }

    /// <summary>
    /// Two sides becoming hostile to each other through an anchor (spec "Sides and hostility"). Slots: <c>{date}</c>,
    /// <c>{side}</c> and <c>{otherSide}</c>, the two sides' names in the order the effect names them. Required when an
    /// anchor can make two sides hostile.
    /// </summary>
    public ChronicleTemplate? BecomeHostile { get; init; }

    /// <summary>
    /// Two sides making peace, their hostility ended by an anchor. Slots: <c>{date}</c>, <c>{side}</c> and
    /// <c>{otherSide}</c>, as for <see cref="BecomeHostile"/>. Required when an anchor can end two sides' hostility.
    /// </summary>
    public ChronicleTemplate? MakePeace { get; init; }

    /// <summary>
    /// A character killed because an item they were bound to was destroyed (design §5). Slots: <c>{date}</c>,
    /// <c>{character}</c> and <c>{item}</c>. Required when a character is bound to an item.
    /// </summary>
    public ChronicleTemplate? BoundKilled { get; init; }

    /// <summary>
    /// An army losing morale because an item its faction was bound to was destroyed (design §5). Slots: <c>{date}</c>,
    /// <c>{army}</c> and <c>{item}</c>. Required when a faction is bound to an item.
    /// </summary>
    public ChronicleTemplate? BoundMoraleLost { get; init; }

    /// <summary>
    /// An item's maker holding it again for the first time, so that their faction's armies gain strength and morale (design
    /// §5). Slots: <c>{date}</c>, <c>{holder}</c> for the maker and <c>{item}</c>. Required when an item has a returned to
    /// maker effect.
    /// </summary>
    public ChronicleTemplate? ReturnedToMaker { get; init; }
}

/// <summary>
/// An extra way the scenario can end a run, on top of the ending rule (<see cref="EndingRule"/>), checked at the end
/// of every tick in the order the scenario lists them, before the ending rule. The first that holds ends the run, and
/// its template writes the chronicle's closing entry.
/// </summary>
public abstract record EndCondition(string Id, ChronicleTemplate Template);

/// <summary>Holds once the run's date has reached <paramref name="Date"/>. Template slot: <c>{date}</c>.</summary>
public sealed record DateEndCondition(string Id, CalendarDate Date, ChronicleTemplate Template) : EndCondition(Id, Template);

/// <summary>
/// Holds once <paramref name="Character"/> has reached <paramref name="Place"/>: they are there at the end of a tick,
/// or arrived there during it. Template slots: <c>{date}</c>, <c>{character}</c> and <c>{place}</c>.
/// </summary>
public sealed record ReachesEndCondition(string Id, string Character, string Place, ChronicleTemplate Template)
    : EndCondition(Id, Template);
