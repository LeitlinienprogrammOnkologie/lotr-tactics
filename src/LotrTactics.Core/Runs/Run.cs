using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A scenario played once, from its start date to its ending. Tick 0 is the scenario's start date, and each tick is one
/// day on the scenario's calendar. Everything a run does is a pure function of its scenario, its seed, Fate's inputs and how
/// many days it is played on past its ending (ADR-0004).
/// </summary>
/// <remarks>
/// Each chronicle entry records which factions know about it. The start and a date ending are known to every
/// faction. A company's movements, and its member reaching a place, are known to its members' factions and to any
/// faction that sighted it that day. An army's movements are known to its own faction, and so is the army losing its
/// leader, which is also known to the leader's faction. A battle beginning and ending, an army destroyed, retreating
/// or routing in it, and a character killed or taken in it, are known to the factions that have had an army or an active
/// character at the place while it lasted, and a character falling in an overrun to the factions with an army or an
/// active character at the place (<see cref="FightBattles"/>). A place changing owner is known to its old and new owners. A
/// sighting, of a company or an army and by a company or an army, is known to the
/// factions that made it. An anchor firing, and what its effects bring about, is known to the factions of the
/// characters it names, those it plants a belief in, those of the armies it acts on and those whose dispositions it
/// shifts, or to every faction if it names none (<see cref="Write(AnchorFiring)"/>), except that a faction changing
/// side, and two sides becoming hostile or making peace, are known to every faction. What an item's destruction does to
/// those bound to it is also known to the factions of those travelling with a character it kills, and to that of an army
/// it disheartens. An item back with its maker is known to their faction and those travelling with them. Encounters, changes of state and escapes are known as
/// <see cref="SettleEncountersAndEscapes"/> says, and so is an item the winners of an encounter take. A will
/// failing and a claim are known to the factions of those travelling with the character (<see cref="SettleItemEffects"/>),
/// and so is an attempt to take an item from a companion and the item changing hands (<see cref="SettleLures"/>).
/// An item being put on is known to the factions of those travelling with its holder and, through its signal, to the
/// faction the signal goes to. A dominated character going free, at the end of the day or through an anchor, is known to
/// their faction and their dominator's (<see cref="SettleDominations"/>). An incident is known to the factions of the
/// company or army that met it (<see cref="MeetIncidents"/>), and one that gives a company away also to the factions of
/// a side hostile to it.
/// A company's factions are those of its members who act. A faction's leader being succeeded is known to every faction
/// (<see cref="SettleSuccessions"/>), and so is a faction changing side as it is swayed at the end of the day
/// (<see cref="SettleSway"/>), which has no entries of its own. The verdict's entry
/// (<see cref="SettleVerdict"/>) and the ending rule's closing entries are known to every faction.
/// </remarks>
public sealed partial class Run
{
    private readonly CompanyList _companies;
    private readonly ArmyList _armies;
    private readonly BeliefList _beliefs;
    private readonly SightedCompanies _sighted = new();
    private DateInWords? _today;
    private readonly KeyedRandom _random;
    private readonly AnchorEngine _anchors;
    private readonly CharacterStates _states;
    private readonly ItemHolders _items;
    private readonly PlaceOwners _owners;
    private readonly FactionLeaders _leaders;
    private readonly Lookout _lookout;
    private readonly CompaniesAndArmies _companiesAndArmies;
    private readonly RoutesWeighed _routes;
    private readonly RestingCompanies _resting;
    private readonly Knowers _knowers;
    private TickContext? _now;
    private readonly WorkCounter _work = new();

    private Run(Scenario scenario, ulong seed, IReadOnlyList<FateInput> fate)
    {
        Scenario = scenario;
        Seed = seed;
        Date = scenario.Start;
        _companies = new CompanyList(scenario.Companies, scenario.Map, _work);

        _fielded.AddRange(scenario.Armies);
        _beliefs = new BeliefList(scenario.Factions.Select(StartingBeliefs), _work);
        _random = new KeyedRandom(seed, _work);
        Fate = new FateAccount(scenario, fate);
        _dispositions = new FactionDispositions(scenario, _work);
        _armies = new ArmyList(scenario.Armies, scenario.Map, _dispositions, _work);
        _states = new CharacterStates(scenario, _dispositions, _work);
        _items = new ItemHolders(scenario);
        _owners = new PlaceOwners(scenario, _dispositions);
        _takingPlaces = new Captures(_armies, _owners, _dispositions, scenario.Map, _work);
        _leaders = new FactionLeaders(scenario);
        _pools = new CharacterPools(scenario);
        _goals = new CharacterGoals(scenario);
        _anchors = new AnchorEngine(scenario, Fate);
        _incidents = new IncidentDraws(scenario);
        _endingRule = new EndingRuleCheck(scenario, _states, _dispositions, _work);
        _lookout = new Lookout(scenario.Map, scenario.DetectionReach, _companies, _armies, _work);
        _companiesAndArmies = new CompaniesAndArmies(_companies, _armies, _states, _dispositions, _random);
        _routes = new RoutesWeighed(scenario, _work);
        _knowers = new Knowers(scenario, _work);
        _resting = new RestingCompanies(_companies, _armies, _states, _goals, _anchors);
        _led = new LedArmies(_armies, _companies, _states, _work);
        Write(scenario.Templates.Start, EveryFaction);
        Fate.MakeDue(Tick);
    }

    public Scenario Scenario { get; }

    public ulong Seed { get; }

    /// <summary>
    /// The current tick: the one <see cref="SimulateTick"/> simulates next, or once the run is over, the last one simulated:
    /// the one it ended on, or the last it has been played on to (<see cref="PlayOn"/>).
    /// </summary>
    public int Tick { get; private set; }

    /// <summary>The calendar date of <see cref="Tick"/>.</summary>
    public CalendarDate Date { get; private set; }

    public Chronicle Chronicle { get; } = new();

    /// <summary>
    /// The companies and where they stand, in the order the scenario lists them. Anchors can change them: a company that
    /// loses its last member is gone, and one formed during the run comes after those already there.
    /// </summary>
    public IReadOnlyList<Company> Companies => _companies;

    /// <summary>The armies and where they stand, in the order the scenario lists them.</summary>
    public IReadOnlyList<Army> Armies => _armies;

    /// <summary>What each faction believes, in the order the scenario lists the factions.</summary>
    public IReadOnlyList<FactionBeliefs> Beliefs => _beliefs;

    /// <summary>Every anchor that has rolled so far, in the order they rolled, and whether it fired.</summary>
    public IReadOnlyList<AnchorRoll> AnchorRolls => _anchors.Rolls;

    /// <summary>Fate's points and placements in this run (design §3).</summary>
    public FateAccount Fate { get; }

    /// <summary>
    /// Every input Fate has given this run: those it started with, as given, then those made live (<see cref="Place"/>,
    /// <see cref="Withdraw"/>), in the order they were made. Starting a run with them replays it exactly (ADR-0004).
    /// </summary>
    public IReadOnlyList<FateInput> FateInputs => Fate.Inputs;

    /// <summary>
    /// How the run ended, or null while it is still going: the id of the end condition that ended it, or one of the
    /// ending rule's own (<see cref="EndingRule.Endings"/>): a side winning, such as <c>west-wins</c>, a draw, or undecided.
    /// </summary>
    public string? EndedBy { get; private set; }

    /// <summary>Whether the run has ended. It stays so however far it is played on (<see cref="PlayOn"/>).</summary>
    public bool IsOver => EndedBy is not null;

    /// <summary>The work simulating the run's days has taken so far (design §12).</summary>
    public WorkCounts Work => _work.Counts;

    /// <summary>The id of the faction that owns <paramref name="place"/> now, or null if no one does (design §5).</summary>
    /// <exception cref="KeyNotFoundException">The scenario's map has no place with this id.</exception>
    public string? OwnerOf(string place) => _owners.Of(place);

    /// <summary>How strongly <paramref name="place"/> is built for defence: 0 for an open place (design §5).</summary>
    /// <exception cref="KeyNotFoundException">The scenario's map has no place with this id.</exception>
    public int FortificationsOf(string place) =>
        Scenario.Map.HasPlace(place) ? Scenario.FortificationsOf(place) : throw new KeyNotFoundException($"The map has no place '{place}'.");

    /// <summary>What <paramref name="faction"/> believes now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public FactionBeliefs BeliefsOf(string faction) =>
        _beliefs.Of(faction);

    /// <summary>Starts a run on its scenario's start date. The chronicle holds the start entry.</summary>
    public static Run Start(Scenario scenario, ulong seed) => Start(scenario, seed, []);

    /// <summary>
    /// Starts a run on its scenario's start date, in which Fate makes <paramref name="fate"/>, each on its tick. The
    /// chronicle holds the start entry.
    /// </summary>
    /// <exception cref="FateException">
    /// An input cannot be made in the scenario: a placement is on none of its anchors, is one the scenario's price never
    /// allows or doesn't allow beside those standing (<see cref="FatePrice"/>), is on a tick before 0, or goes over the fate
    /// budget even if every withdrawal comes before its anchor rolls; or a withdrawal finds no placement standing.
    /// </exception>
    public static Run Start(Scenario scenario, ulong seed, IReadOnlyList<FateInput> fate)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(fate);
        FateAccount.Check(scenario, fate);
        return new Run(scenario, seed, fate);
    }

    /// <summary>
    /// Fate puts points on <paramref name="anchor"/> now, on the current tick: those that shift its probability by
    /// <paramref name="shift"/> percentage points, or <paramref name="shift"/> points themselves where the scenario prices
    /// them by the odds (<see cref="Placement"/>). It takes effect from the start of this tick, before the day is
    /// simulated, as a placement given to <see cref="Start(Scenario, ulong, IReadOnlyList{FateInput})"/> for this tick
    /// does. On an anchor that has already rolled it is too late: it has no effect and costs nothing.
    /// </summary>
    /// <returns>The placement made, timestamped with the current tick. It joins <see cref="FateInputs"/>.</returns>
    /// <exception cref="FateException">
    /// The run cannot take it, and is unchanged: the placement is on none of the scenario's anchors, is one the scenario's
    /// price never allows or doesn't allow beside those standing now, or costs more than the points free now. Nor can the
    /// run take it if starting the run with <see cref="FateInputs"/> and it would be rejected, which counts every placement
    /// as standing until withdrawn: when it takes points a placement given for a later tick needs, or those of placements
    /// made too late, or when one given for a later tick could not stand beside it.
    /// </exception>
    /// <exception cref="InvalidOperationException">The run is over.</exception>
    public Placement Place(string anchor, int shift) => MakeNow(new Placement(anchor, shift, Tick));

    /// <summary>
    /// Fate takes back every placement standing on <paramref name="anchor"/> now, on the current tick, for a refund, in full
    /// or not as the scenario's price says (<see cref="Withdrawal"/>). It takes effect from the start of this tick, before
    /// the day is simulated, as a withdrawal given to
    /// <see cref="Start(Scenario, ulong, IReadOnlyList{FateInput})"/> for this tick does.
    /// </summary>
    /// <returns>The withdrawal made, timestamped with the current tick. It joins <see cref="FateInputs"/>.</returns>
    /// <exception cref="FateException">
    /// The run cannot take it, and is unchanged: the anchor is not one of the scenario's, or no placement stands on it,
    /// because none was made or those made were spent when it rolled. Nor can the run take it if starting the run with
    /// <see cref="FateInputs"/> and it would be rejected: when a withdrawal given for a later tick would find nothing
    /// standing, or what is lost leaves too little for a placement given for one.
    /// </exception>
    /// <exception cref="InvalidOperationException">The run is over.</exception>
    public Withdrawal Withdraw(string anchor) => MakeNow(new Withdrawal(anchor, Tick));

    private T MakeNow<T>(T input)
        where T : FateInput
    {
        if (IsOver)
        {
            throw new InvalidOperationException($"The run ended on tick {EndedOn} ({EndedBy}) and Fate can no longer act on it.");
        }

        Fate.MakeNow(input);
        return input;
    }

    /// <summary>Plays a run from its start date until it ends.</summary>
    public static Run Complete(Scenario scenario, ulong seed) => Complete(scenario, seed, []);

    /// <summary>Plays a run from its start date until it ends, with Fate making <paramref name="fate"/>, each on its tick.</summary>
    /// <exception cref="FateException">An input cannot be made in the scenario, as for <see cref="Start(Scenario, ulong, IReadOnlyList{FateInput})"/>.</exception>
    public static Run Complete(Scenario scenario, ulong seed, IReadOnlyList<FateInput> fate)
    {
        var run = Start(scenario, seed, fate);
        while (!run.IsOver)
        {
            run.SimulateTick();
        }

        return run;
    }

    /// <summary>
    /// Simulates the current tick: moving every company in the order they stand at the start of the day, each deciding
    /// on what its factions believed at the start of the day, with the anchors that need its members where it stands
    /// rolling whenever it stands at a place about to choose its way, then marching every army in the order they stand,
    /// each deciding on what its faction believed at the start of the day, with the company of each army's leader going
    /// where its army goes instead of its own way (<see cref="ArmyLeaders"/>), then letting companies detect each other where
    /// they stand at the end of the day, then fighting a round of battle wherever armies of hostile sides stand at the
    /// same place, with the characters at those battles, and those overrun by a hostile army, at risk, the companies of
    /// the leaders of armies that broke and retreated going with them, then settling the encounters those detections
    /// bring, in which no one at risk in a battle that day takes part, and the escapes of subdued characters, then the attempts of those in the grip of an item's lure to take it from a companion, then the
    /// items that have come back to their makers, then the day's
    /// item effects and what the spent pools bring about, then rolling every anchor that is due, then ending every battle an anchor has
    /// left without one side's armies, or a change of side or of hostility has, then taking the leader from every
    /// army whose leader no longer leads it, at a cost in morale, then letting each company, then each army, meet an
    /// incident (<see cref="MeetIncidents"/>), then giving each place where only a hostile side's
    /// armies stand to their faction (<see cref="Captures"/>), then freeing every dominated character whose dominator is no
    /// longer at their place (<see cref="SettleDominations"/>), then handing the leadership of every faction whose leader
    /// was killed or left for good that day to the next in its line of succession (<see cref="Successions"/>), once
    /// every change of state the day brings is settled, then swaying the factions (<see cref="SettleSway"/>): moving their
    /// dispositions by the day's harm to the places they care about, then by the envoys' persuasion contests, then each
    /// faction's leader pulling its disposition toward the side they are in play for, so that a change of side takes effect
    /// from the next day, then parting the companions the day's changes of side and of hostility have put on hostile sides
    /// (<see cref="PartHostileCompanions"/>), then settling the run's verdict if it has none and one's conditions hold
    /// (<see cref="SettleVerdict"/>), then checking the end conditions, then the ending rule (design §10). If one
    /// of them ends the
    /// run, it ends on this tick with that ending's closing
    /// entry. Otherwise the run moves on to the next day.
    /// </summary>
    /// <remarks>
    /// An anchor that fires while companies travel takes effect at once, so the company at the place decides on with it:
    /// a character who joins it travels on with it, and goals it rewrites decide where it goes. Its entry comes after the
    /// movement entries before it. The armies' movement entries come after the companies', and the battle entries after
    /// the sightings. A company formed during the
    /// day, such as by a character leaving theirs, first travels the next day, and one whose members have all joined
    /// another company that travelled is gone. Every sighting renews its faction's beliefs, but the chronicle only has an
    /// entry for one that is news to the faction (<see cref="BeliefList.Learn"/>, after the scenario's days unseen), and
    /// only for the first company to make it that day, and in a scenario that writes only sightings of enemies, only for
    /// a company hostile to the faction (<see cref="SightingNews"/>).
    /// </remarks>
    /// <exception cref="InvalidOperationException">The run is over.</exception>
    public void SimulateTick()
    {
        if (IsOver)
        {
            throw new InvalidOperationException($"The run ended on tick {EndedOn} ({EndedBy}) and cannot simulate another tick.");
        }

        SimulateDay();
        if (!IsOver)
        {
            MoveToNextDay();
            Fate.MakeDue(Tick);
        }
    }

    private void MoveToNextDay()
    {
        Tick++;
        Date = Scenario.Calendar.NextDay(Date);
        _today = null;
    }

    /// <summary>
    /// Simulates the day of the current tick, as <see cref="SimulateTick"/> says, and ends the run if an end condition or the
    /// ending rule does, unless it is over already and played on (<see cref="PlayOn"/>).
    /// </summary>
    private void SimulateDay()
    {
        var movements = new List<Movement>();
        var travelling = new List<(int AfterMovements, AnchorFiring Firing)>();
        var decisions = Now.Decisions;
        foreach (string pulled in decisions.Pulled)
        {
            _resting.Disturb(pulled);
        }

        int turn = 0;
        Func<Company, Company?> atPlace = AtPlace;
        Func<Company, Company> settingOut = SettingOut;
        var (ids, gone) = (_companies.Ids, _companies.Gone);
        for (; turn < ids.Count; turn++)
        {
            int index = _companies.Gone == gone ? turn : _companies.IndexWithId(ids[turn]);
            if (index >= 0 && _companies[index] is var company && !_resting.Has(company, index))
            {
                _work.TookTurn();
                if (!_led.HasMarching(index)
                    && Travel.OneTick(company, decisions, movements, atPlace, settingOut, DelayOf(company.Id)) is { } moved)
                {
                    index = _companies.IndexWithId(moved.Id, turn);
                    _companies[index] = moved;
                    _resting.Note(moved, index);
                }
            }
        }

        var marches = MarchArmies(decisions);
        _delays.Clear();
        _led.Follow();
        var (searches, armiesSaw, armySightings, detections) = Detection.OneTick(Now, _lookout, _companiesAndArmies);
        List<Sighting> sightings = [.. searches, .. armiesSaw];
        var (news, armyNews) = _beliefs.Learn(sightings, armySightings, Scenario.SightingNews.NewsAgainAfterDays);
        _sighted.Take(sightings);
        int written = 0;
        foreach (var (after, firing) in travelling)
        {
            for (; written < after; written++)
            {
                Write(movements[written], KnowersOf(movements[written]));
            }

            Write(firing);
        }

        for (; written < movements.Count; written++)
        {
            Write(movements[written], KnowersOf(movements[written]));
        }

        foreach (var march in marches)
        {
            Write(march);
        }

        WriteEachOnce(news);
        WriteEachOnce(armyNews);

        var inBattle = FightBattles();
        _led.Follow();
        SettleEncountersAndEscapes(detections, inBattle);
        SettleLures();
        SettleItemEffects();

        foreach (var firing in _anchors.Roll(Now))
        {
            Write(firing);
        }

        foreach (var ended in _battles.EndOver(Now))
        {
            Write(ended);
        }

        SettleLeaderless();
        MeetIncidents(movements, marches);
        SettleCaptures();
        SettleDominations();
        SettleSuccessions();
        SettleSway();
        PartHostileCompanions();
        SettleVerdict();
        if (!IsOver)
        {
            SettleEnding(movements);
        }

        // A company stands at a place about to choose its way: it is there for the anchors to see, and those due roll.
        Company? AtPlace(Company company)
        {
            _companies[_companies.IndexWithId(company.Id, turn)] = company;
            var fired = _anchors.Roll(Now, company);
            if (fired.Count == 0)
            {
                return company;
            }

            foreach (var firing in fired)
            {
                travelling.Add((movements.Count, firing));
            }

            return _companies.WithId(company.Id);
        }

        // A company sets out from a place: the dominated in it stay behind.
        Company SettingOut(Company company)
        {
            if (!_states.IsAnyDominatedIn(company))
            {
                return company;
            }

            _companies[_companies.IndexWithId(company.Id, turn)] = company;
            _states.LeaveDominatedBehind(_companies, company.Id);
            return _companies.WithId(company.Id)!;
        }
    }

    /// <summary>Ends the run on this tick by the first of its end conditions to hold, or else by the ending rule, if either does.</summary>
    /// <param name="movements">What the companies did this tick.</param>
    private void SettleEnding(List<Movement> movements)
    {
        foreach (var condition in Scenario.EndConditions)
        {
            if (Holds(condition, movements))
            {
                EndedBy = condition.Id;
                WriteEnd(condition);
                Fate.Close();
                return;
            }
        }

        SettleEndingRule();
    }

    /// <param name="movements">What the companies did this tick.</param>
    private bool Holds(EndCondition condition, List<Movement> movements) =>
        condition switch
        {
            DateEndCondition date => Date >= date.Date,
            ReachesEndCondition reaches => HasReached(reaches.Character, reaches.Place, movements),
            HeldByEndCondition heldBy => IsHeldBy(heldBy),
            OwnedByEndCondition ownedBy => IsOwnedBy(ownedBy),
            ArmiesBrokenEndCondition broken => AreBroken(broken),
            _ => throw new NotSupportedException($"End condition '{condition.Id}' is a {condition.GetType().Name}, which runs cannot check yet."),
        };

    /// <summary>Whether <paramref name="character"/>'s company is at <paramref name="place"/>, or arrived there this tick.</summary>
    private bool HasReached(string character, string place, List<Movement> movements) =>
        Whereabouts.HasReached(character, place, _companies, movements, _states.Acts);

    /// <summary>
    /// The factions that know what <paramref name="company"/> did this tick: its own members' factions, and those that
    /// sighted it.
    /// </summary>
    private IReadOnlyList<string> KnowersOf(Company company)
    {
        var own = _states.FactionsOf(company);
        var others = _sighted.FactionsThatSaw(company.Id);
        return others.Count == 0 ? own : _knowers.Of(own, others);
    }

    /// <summary>
    /// The factions that know of <paramref name="movement"/>: those of its company as it stands at the end of the day, or
    /// as it was when it moved if it is gone, and those that sighted it.
    /// </summary>
    private IReadOnlyList<string> KnowersOf(Movement movement) =>
        KnowersOf(_companies.WithId(movement.Company.Id) ?? movement.Company);

    /// <summary>
    /// The factions that know <paramref name="anchor"/> fired: those of the characters it names in its preconditions and
    /// effects, those it plants a belief in, those of the armies its effects act on, and those whose dispositions it
    /// shifts, or every faction if it names none. A belief planted in a faction is not known to the factions of the
    /// characters it is about.
    /// </summary>
    private List<string> KnowersOf(Anchor anchor)
    {
        var characters = anchor.Preconditions.OfType<CharactersAtPlace>().SelectMany(at => at.Characters)
            .Concat(anchor.Preconditions.OfType<ItemHeldBy>().Select(held => held.Character))
            .Concat(anchor.Effects.SelectMany(e => e.Involved))
            .ToList();
        var toldFactions = anchor.Effects
            .Select(e => e switch
            {
                PlantPositionBelief plant => plant.Faction,
                PlantHolderBelief plant => plant.Faction,
                AddArmy add => add.Army.Faction,
                ArmyEffect onArmy => Scenario.FieldedArmy(onArmy.Army).Faction,
                ShiftDisposition shift => shift.Faction,
                _ => null,
            })
            .OfType<string>()
            .ToList();
        return characters.Count == 0 && toldFactions.Count == 0
            ? EveryFaction
            : Scenario.InFactionOrder([.. characters.Select(_states.FactionOf).OfType<string>(), .. toldFactions]);
    }

    private List<string> EveryFaction => [.. Scenario.Factions.Select(f => f.Id)];

    /// <summary>What the parts of the current tick work on: the run as it stands now. Made once for each tick.</summary>
    private TickContext Now =>
        _now?.Tick == Tick
            ? _now
            : _now = new(Scenario, Tick, Date, _random, _companies, _states, _items, _pools, _goals, _beliefs, _armies, _owners, _battles, _dispositions, _leaders, _routes, _work);

    /// <summary>
    /// Writes the closing entry. Reaching a place is known to those who know where the character's company is this
    /// tick; any other ending, such as a date passing, to every faction.
    /// </summary>
    private void WriteEnd(EndCondition condition)
    {
        switch (condition)
        {
            case ReachesEndCondition reaches:
                var company = _companies.CompanyOf(reaches.Character)!;
                Write(
                    reaches.Template,
                    KnowersOf(company),
                    (ChronicleSlots.Character, Scenario.Character(reaches.Character).Name),
                    (ChronicleSlots.Place, Scenario.Map.Place(reaches.Place).Name));
                break;
            case HeldByEndCondition heldBy:
                WriteEnd(heldBy);
                break;
            case OwnedByEndCondition ownedBy:
                WriteEnd(ownedBy);
                break;
            case ArmiesBrokenEndCondition broken:
                WriteEnd(broken);
                break;
            default:
                Write(condition.Template, EveryFaction);
                break;
        }
    }

    private void Write(Movement movement, IReadOnlyList<string> knownTo)
    {
        var map = Scenario.Map;
        switch (movement)
        {
            case Departure departure:
                Write(
                    Scenario.Templates.Departure!,
                    knownTo,
                    (ChronicleSlots.Company, departure.Company.Name),
                    (ChronicleSlots.From, map.Place(departure.From).Name),
                    (ChronicleSlots.To, map.Place(departure.To).Name));
                break;
            case Arrival arrival:
                Write(
                    Scenario.Templates.Arrival!,
                    knownTo,
                    (ChronicleSlots.Company, arrival.Company.Name),
                    (ChronicleSlots.Place, map.Place(arrival.Place).Name));
                break;
            default:
                throw new NotSupportedException($"A {movement.GetType().Name} has no chronicle entry yet.");
        }
    }

    /// <summary>
    /// Writes each detection among <paramref name="news"/>, known to the factions that made it. Their sightings follow each
    /// other, in the scenario's faction order (<see cref="Detection.OneTick"/>). A scenario that writes only sightings of
    /// enemies (<see cref="SightingNews.HostileOnly"/>) leaves out the others first, so a detection is written for the
    /// factions it is hostile to, if any.
    /// </summary>
    private void WriteEachOnce(List<Sighting> news)
    {
        if (Scenario.SightingNews.HostileOnly)
        {
            news = news.FindAll(IsOfAnEnemy);
        }

        for (int next, i = 0; i < news.Count; i = next)
        {
            var first = news[i];
            for (next = i + 1; next < news.Count && first.IsOfTheSameDetectionAs(news[next]); next++)
            {
            }

            Write(first, next == i + 1 ? _knowers.Only(first.Faction) : _knowers.Of([], news[i..next].ConvertAll(s => s.Faction)));
        }
    }

    /// <summary>
    /// Whether <paramref name="sighting"/> is of a company on a side hostile to the faction that made it, as the faction's
    /// side and the company's members who act are now (<see cref="CharacterStates.ActingIn"/>).
    /// </summary>
    private bool IsOfAnEnemy(Sighting sighting) =>
        _states.AreAnyHostile([_dispositions.SideOf(sighting.Faction)], _states.ActingIn(_companies.WithId(sighting.Company)!).Sides);

    private void Write(Sighting sighting, IReadOnlyList<string> knownTo) =>
        WriteWhere(
            Scenario.Templates.SightingAtPlace!,
            Scenario.Templates.SightingOnRoute!,
            sighting.Position,
            knownTo,
            NameOfSearcher(sighting.Searcher),
            _companies.WithId(sighting.Company)!.Name);

    /// <summary>
    /// Writes an event between the company named <paramref name="searcher"/> and the one named
    /// <paramref name="company"/>, where the latter stands: with <paramref name="atPlace"/> and the <c>{place}</c> slot,
    /// or with <paramref name="onRoute"/> and the <c>{from}</c> and <c>{to}</c> slots for where it was coming from and
    /// making for.
    /// </summary>
    private void WriteWhere(
        ChronicleTemplate atPlace, ChronicleTemplate onRoute, Position where, IReadOnlyList<string> knownTo, string searcher, string company)
    {
        var map = Scenario.Map;
        switch (where)
        {
            case AtPlace at:
                Write(
                    atPlace,
                    knownTo,
                    (ChronicleSlots.Searcher, searcher),
                    (ChronicleSlots.Company, company),
                    (ChronicleSlots.Place, map.Place(at.Place).Name));
                break;
            case OnRoute on:
                Write(
                    onRoute,
                    knownTo,
                    (ChronicleSlots.Searcher, searcher),
                    (ChronicleSlots.Company, company),
                    (ChronicleSlots.From, map.Place(on.From).Name),
                    (ChronicleSlots.To, map.Place(on.To).Name));
                break;
            default:
                throw new NotSupportedException($"An event at a {where.GetType().Name} has no chronicle entry yet.");
        }
    }

    /// <param name="knownTo">The ids of the factions that know about the event, in the scenario's faction order.</param>
    private void Write(ChronicleTemplate template, IReadOnlyList<string> knownTo, params ReadOnlySpan<(string Slot, string Value)> values) =>
        Chronicle.Add(new ChronicleEntry(Tick, _today ??= new DateInWords(Scenario.Calendar, Date), template, values) { KnownTo = knownTo });
}