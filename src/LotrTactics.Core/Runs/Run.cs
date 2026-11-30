using LotrTactics.Core.Anchors;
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
/// day on the scenario's calendar. Everything a run does is a pure function of its scenario and seed (ADR-0004).
/// </summary>
/// <remarks>
/// Each chronicle entry records which factions know about it. The start and a date ending are known to every
/// faction. A company's movements, and its member reaching a place, are known to its members' factions and to any
/// faction that sighted it that day. A sighting is known to the factions that made it. An anchor firing, and what its
/// effects bring about, is known to the factions of the characters it names and those it plants a belief in, or to
/// every faction if it names none (<see cref="Write(AnchorFiring)"/>). Encounters, changes of state and escapes
/// are known as <see cref="SettleEncountersAndEscapes"/> says, and so is an item the winners of an encounter take. A will
/// failing and a claim are known to the factions of those travelling with the character (<see cref="SettleItemEffects"/>),
/// and so is an attempt to take an item from a companion and the item changing hands (<see cref="SettleLures"/>).
/// An item being put on is known to the factions of those travelling with its holder and, through its signal, to the
/// faction the signal goes to.
/// A company's factions are those of its members who act. The ending rule's closing entries are known to every faction.
/// </remarks>
public sealed partial class Run
{
    private readonly List<Company> _companies;
    private readonly List<FactionBeliefs> _beliefs;
    private readonly KeyedRandom _random;
    private readonly AnchorEngine _anchors;
    private readonly CharacterStates _states;
    private readonly ItemHolders _items;

    private Run(Scenario scenario, ulong seed, IReadOnlyList<FateInput> fate)
    {
        Scenario = scenario;
        Seed = seed;
        Date = scenario.Start;
        _companies = [.. scenario.Companies];
        _beliefs = [.. scenario.Factions.Select(StartingBeliefs)];
        _random = new KeyedRandom(seed);
        Fate = new FateAccount(scenario.Fate, fate);
        _states = new CharacterStates(scenario);
        _items = new ItemHolders(scenario);
        _pools = new CharacterPools(scenario);
        _goals = new CharacterGoals(scenario);
        _anchors = new AnchorEngine(scenario, seed, Fate, _states, _items, _pools, _goals, _beliefs);
        _endingRule = new EndingRuleCheck(scenario, _states);
        Write(scenario.Templates.Start, EveryFaction);
        Fate.MakeDue(Tick);
    }

    public Scenario Scenario { get; }

    public ulong Seed { get; }

    /// <summary>The current tick: the one <see cref="SimulateTick"/> simulates next, or the last one once the run is over.</summary>
    public int Tick { get; private set; }

    /// <summary>The calendar date of <see cref="Tick"/>.</summary>
    public CalendarDate Date { get; private set; }

    public Chronicle Chronicle { get; } = new();

    /// <summary>
    /// The companies and where they stand, in the order the scenario lists them. Anchors can change them: a company that
    /// loses its last member is gone, and one formed during the run comes after those already there.
    /// </summary>
    public IReadOnlyList<Company> Companies => _companies;

    /// <summary>What each faction believes, in the order the scenario lists the factions.</summary>
    public IReadOnlyList<FactionBeliefs> Beliefs => _beliefs;

    /// <summary>Every anchor that has rolled so far, in the order they rolled, and whether it fired.</summary>
    public IReadOnlyList<AnchorRoll> AnchorRolls => _anchors.Rolls;

    /// <summary>Fate's points and placements in this run (design §3).</summary>
    public FateAccount Fate { get; }

    /// <summary>
    /// How the run ended, or null while it is still going: the id of the end condition that ended it, or one of the
    /// ending rule's own (<see cref="EndingRule.Endings"/>): a side winning, a draw, or undecided.
    /// </summary>
    public string? EndedBy { get; private set; }

    public bool IsOver => EndedBy is not null;

    /// <summary>What <paramref name="faction"/> believes now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public FactionBeliefs BeliefsOf(string faction) =>
        _beliefs.Find(b => string.Equals(b.Faction, faction, StringComparison.Ordinal))
        ?? throw new KeyNotFoundException($"The scenario has no faction '{faction}'.");

    /// <summary>Starts a run on its scenario's start date. The chronicle holds the start entry.</summary>
    public static Run Start(Scenario scenario, ulong seed) => Start(scenario, seed, []);

    /// <summary>
    /// Starts a run on its scenario's start date, in which Fate makes <paramref name="fate"/>, each on its tick. The
    /// chronicle holds the start entry.
    /// </summary>
    /// <exception cref="FateException">
    /// An input cannot be made in the scenario: a placement is on none of its anchors, shifts by 0 or by more than 100
    /// percentage points, is on a tick before 0, or goes over the fate budget even if every withdrawal is refunded; or a
    /// withdrawal finds no placement standing.
    /// </exception>
    public static Run Start(Scenario scenario, ulong seed, IReadOnlyList<FateInput> fate)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(fate);
        FateAccount.Check(scenario, fate);
        return new Run(scenario, seed, fate);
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
    /// Simulates the current tick: moving every company in the order the scenario lists them, each deciding on what its
    /// factions believed at the start of the day, then letting companies detect each other where they stand at the end
    /// of the day, then settling the encounters those detections bring and the escapes of subdued characters, then the
    /// attempts of those in the grip of an item's lure to take it from a companion, then the day's item effects and the
    /// wills they spend, then rolling the anchors that are due and applying their effects, then checking the end
    /// conditions, then the ending rule (design §10). If one of them ends the run, it ends on this tick with that ending's
    /// closing entry. Otherwise the run moves on to the next day.
    /// </summary>
    /// <remarks>
    /// Every sighting renews its faction's beliefs, but the chronicle only has an entry for one that is news to the
    /// faction (<see cref="FactionBeliefs.IsNews"/>), and only for the first company to make it that day.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The run is over.</exception>
    public void SimulateTick()
    {
        if (IsOver)
        {
            throw new InvalidOperationException($"The run ended on tick {Tick} ({EndedBy}) and cannot simulate another tick.");
        }

        var movements = new List<Movement>();
        var context = new DecisionContext(Scenario, Tick, _random, [.. _beliefs]) { Acts = _states.Acts, GoalsOf = _goals.Of };
        for (int i = 0; i < _companies.Count; i++)
        {
            _companies[i] = Travel.OneTick(_companies[i], context, movements);
        }

        var sightings = Detection.OneTick(_companies, Scenario, _random, Tick, Date, _states.Acts);
        var news = sightings.Where(s => BeliefsOf(s.Faction).IsNews(s)).DistinctBy(s => (s.Faction, s.Company)).ToList();
        foreach (var sighting in sightings)
        {
            int i = _beliefs.FindIndex(b => string.Equals(b.Faction, sighting.Faction, StringComparison.Ordinal));
            _beliefs[i] = _beliefs[i].Learn(sighting);
        }

        foreach (var movement in movements)
        {
            Write(movement, KnowersOf(movement.Company.Id, sightings));
        }

        foreach (var detection in news.GroupBy(s => (s.Searcher, s.Company)))
        {
            Write(detection.First(), Ordered(detection.Select(s => s.Faction)));
        }

        SettleEncountersAndEscapes(sightings);
        SettleLures();
        SettleItemEffects();

        foreach (var firing in _anchors.Roll(Tick, Date, _companies, movements))
        {
            Write(firing);
        }

        foreach (var condition in Scenario.EndConditions)
        {
            if (Holds(condition, movements))
            {
                EndedBy = condition.Id;
                WriteEnd(condition, sightings);
                Fate.Close();
                return;
            }
        }

        if (EndsByEndingRule())
        {
            return;
        }

        Tick++;
        Date = Scenario.Calendar.NextDay(Date);
        Fate.MakeDue(Tick);
    }

    /// <param name="movements">What the companies did this tick.</param>
    private bool Holds(EndCondition condition, List<Movement> movements) =>
        condition switch
        {
            DateEndCondition date => Date >= date.Date,
            ReachesEndCondition reaches => HasReached(reaches.Character, reaches.Place, movements),
            HeldByEndCondition heldBy => IsHeldBy(heldBy),
            _ => throw new NotSupportedException($"End condition '{condition.Id}' is a {condition.GetType().Name}, which runs cannot check yet."),
        };

    /// <summary>Whether <paramref name="character"/>'s company is at <paramref name="place"/>, or arrived there this tick.</summary>
    private bool HasReached(string character, string place, List<Movement> movements) =>
        Whereabouts.IsAt(character, place, _companies, movements, _states.Acts);

    /// <summary>
    /// The factions that know what <paramref name="company"/> did this tick: its own members' factions, and those that
    /// sighted it.
    /// </summary>
    private List<string> KnowersOf(string company, List<Sighting> sightings) =>
        Ordered([
            .. Detection.FactionsOf(CompanyWithId(company), Scenario, _states.Acts),
            .. sightings.Where(s => string.Equals(s.Company, company, StringComparison.Ordinal)).Select(s => s.Faction)]);

    /// <summary>
    /// The factions that know <paramref name="anchor"/> fired: those of the characters it names in its preconditions and
    /// effects, and those it plants a belief in, or every faction if it names none. A belief planted in a faction is not
    /// known to the factions of the characters it is about.
    /// </summary>
    private List<string> KnowersOf(Anchor anchor)
    {
        var characters = anchor.Preconditions.OfType<CharactersAtPlace>().SelectMany(at => at.Characters)
            .Concat(anchor.Effects.SelectMany(CharactersIn))
            .ToList();
        var plantedIn = anchor.Effects
            .Select(e => e switch { PlantPositionBelief plant => plant.Faction, PlantHolderBelief plant => plant.Faction, _ => null })
            .OfType<string>()
            .ToList();
        return characters.Count == 0 && plantedIn.Count == 0
            ? EveryFaction
            : Ordered([.. characters.Select(Scenario.FactionOf).OfType<string>(), .. plantedIn]);

        static IEnumerable<string> CharactersIn(AnchorEffect effect) =>
            effect switch
            {
                MoveCharacter move => [move.Character],
                JoinCompany join => [join.Character, join.CompanyOf],
                LeaveCompany leave => [leave.Character],
                ChangeState change => change.ByCompanyOf is { } by ? [change.Character, by] : [change.Character],
                TransferItem transfer => transfer.From is { } from ? [transfer.To, from] : [transfer.To],
                DestroyItem destroy => destroy.Holder is { } holder ? [holder] : [],
                AdjustPool adjust => [adjust.Character],
                RewriteGoals rewrite => [rewrite.Character],
                PlantPositionBelief or PlantHolderBelief => [],
                _ => throw new NotSupportedException($"A {effect.GetType().Name} has no rule yet for which factions know about it."),
            };
    }

    /// <summary><paramref name="factions"/> once each, in the scenario's faction order.</summary>
    private List<string> Ordered(IEnumerable<string> factions) =>
        Scenario.Factions.Select(f => f.Id).Where(f => factions.Contains(f, StringComparer.Ordinal)).ToList();

    private List<string> EveryFaction => [.. Scenario.Factions.Select(f => f.Id)];

    /// <summary>
    /// Writes the closing entry. Reaching a place is known to those who know where the character's company is this
    /// tick; any other ending, such as a date passing, to every faction.
    /// </summary>
    private void WriteEnd(EndCondition condition, List<Sighting> sightings)
    {
        switch (condition)
        {
            case ReachesEndCondition reaches:
                var company = _companies.Find(c => c.Members.Contains(reaches.Character, StringComparer.Ordinal))!;
                Write(
                    reaches.Template,
                    KnowersOf(company.Id, sightings),
                    (ChronicleSlots.Character, Scenario.Character(reaches.Character).Name),
                    (ChronicleSlots.Place, Scenario.Map.Place(reaches.Place).Name));
                break;
            case HeldByEndCondition heldBy:
                WriteEnd(heldBy);
                break;
            default:
                Write(condition.Template, EveryFaction);
                break;
        }
    }

    private void Write(Movement movement, List<string> knownTo)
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

    private void Write(Sighting sighting, List<string> knownTo)
    {
        var map = Scenario.Map;
        string searcher = CompanyWithId(sighting.Searcher).Name;
        string company = CompanyWithId(sighting.Company).Name;
        switch (sighting.Position)
        {
            case AtPlace at:
                Write(
                    Scenario.Templates.SightingAtPlace!,
                    knownTo,
                    (ChronicleSlots.Searcher, searcher),
                    (ChronicleSlots.Company, company),
                    (ChronicleSlots.Place, map.Place(at.Place).Name));
                break;
            case OnRoute on:
                Write(
                    Scenario.Templates.SightingOnRoute!,
                    knownTo,
                    (ChronicleSlots.Searcher, searcher),
                    (ChronicleSlots.Company, company),
                    (ChronicleSlots.From, map.Place(on.From).Name),
                    (ChronicleSlots.To, map.Place(on.To).Name));
                break;
            default:
                throw new NotSupportedException($"A sighting at a {sighting.Position.GetType().Name} has no chronicle entry yet.");
        }
    }

    private Company CompanyWithId(string id) => _companies.Find(c => string.Equals(c.Id, id, StringComparison.Ordinal))!;

    /// <param name="knownTo">The ids of the factions that know about the event, in the scenario's faction order.</param>
    private void Write(ChronicleTemplate template, List<string> knownTo, params ReadOnlySpan<(string Slot, string Value)> values)
    {
        string date = Scenario.Calendar.Format(Date);
        Chronicle.Add(new ChronicleEntry(Tick, date, template.Render([(ChronicleSlots.Date, date), .. values])) { KnownTo = knownTo });
    }
}