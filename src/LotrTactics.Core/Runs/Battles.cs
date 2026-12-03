using System.Collections.Immutable;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A battle being fought at <paramref name="Place"/> (design §9): how many rounds it has lasted, the troops each side
/// has lost in it, and the factions that have had an army or an active character there while it lasted, who know of it.
/// </summary>
/// <param name="Losses">The troops each side has lost in the battle, by the side's id; a side that has lost none may be missing.</param>
/// <param name="Factions">The ids of the factions that have had an army or an active character at the place during the battle.</param>
internal sealed record Battle(string Place, int Rounds, ImmutableSortedDictionary<string, int> Losses, ImmutableSortedSet<string> Factions)
{
    /// <summary>The troops <paramref name="side"/> has lost in the battle.</summary>
    public int LossesOf(Side side) => Losses.GetValueOrDefault(side.Id);
}

/// <summary>Something that happened in a battle that the chronicle tells of.</summary>
internal abstract record BattleEvent(Battle Battle);

/// <summary>Armies of two hostile sides have joined battle at the battle's place.</summary>
internal sealed record BattleBegan(Battle Battle) : BattleEvent(Battle);

/// <summary><paramref name="Army"/>, as its last round left it, was brought to zero strength and is gone.</summary>
internal sealed record ArmyDestroyed(Battle Battle, Army Army) : BattleEvent(Battle);

/// <summary>
/// <paramref name="Army"/>'s morale broke, and it retreated along a route from the battle's place to
/// <paramref name="To"/>.
/// </summary>
internal sealed record ArmyRetreated(Battle Battle, Army Army, string To) : BattleEvent(Battle);

/// <summary><paramref name="Army"/>'s morale broke with nowhere to retreat to, or fell below the rout threshold, and it routed and is gone.</summary>
internal sealed record ArmyRouted(Battle Battle, Army Army) : BattleEvent(Battle);

/// <summary>The battle is over: no two hostile sides have armies left at the place.</summary>
internal sealed record BattleEnded(Battle Battle) : BattleEvent(Battle);

/// <summary>
/// The battles being fought in a run, and the one way they go on: a round a day (design §9, spec "Battles"). Armies of
/// hostile sides at the same place at the end of movement are at battle there, and fight one round each tick until no
/// two hostile sides have armies left at the place. Armies on routes never fight, and neutral armies fight no one. An army's side is
/// its faction's as it is now, so a faction changing side can begin a battle, or end one (spec "What a change of side
/// does").
/// </summary>
/// <remarks>
/// <para>
/// In a round, each side's effective strength is its armies' strength, each scaled by its morale (out of
/// <see cref="Army.HighestMorale"/>), times 1 plus <see cref="BattleRules.LeadershipBonus"/> times the best leadership
/// among the side's active characters at the place, its army leaders among them (0 with none). Each side strikes with
/// its effective strength times <see cref="BattleRules.CasualtyRate"/> in troops, and its strike is split among the sides
/// hostile to it that have armies at the place in proportion to their effective strength (evenly if none of them has
/// any), so with only one such side it all falls on that one. A side loses the sum of what is aimed at it, shared among
/// its armies by their strength; each army's share is scaled by 1 plus <see cref="BattleRules.Noise"/> times a standard normal draw (never below 0), rounded to a whole
/// number, and capped at its strength. The garrison, the armies of the side of the place's owner at the time of the round,
/// have their share divided by 1 plus <see cref="BattleRules.FortificationsFactor"/> times the place's fortifications
/// before rounding, so a battle at a fortified place, a siege, lasts longer. Every side's losses are settled against the
/// armies as they stood before the round. A side with no side hostile to it at the place, such as an ally standing by
/// with no enemy of its own there, neither strikes nor is struck.
/// Each army then loses that share of its strength in morale, times <see cref="BattleRules.MoraleLoss"/>, never falling
/// below 0. An army brought to zero strength is destroyed and leaves the run.
/// </para>
/// <para>
/// After the round, an army whose morale is below <see cref="BattleRules.BreakThreshold"/> breaks. It retreats onto a
/// route from the place to an adjacent place where no army of a side hostile to it stands, preferring a place its own side
/// owns, then the shorter route, then the route listed first on the map; it is on that route from then on, out of the
/// battle, and marches on to its end. With no such route, or with morale below <see cref="BattleRules.RoutThreshold"/>,
/// it routs and leaves the run. Retreating is a rule of battle, not a decision, so it reads where the armies truly
/// stand. Armies break side by side in declaration order, each side's in the order they stand, and a retreat never depends on another army's.
/// </para>
/// <para>
/// Places are settled in map order, and at each the armies of each side in declaration order, in the order they stand.
/// The noise draws from the stream "battle casualties" at (the army's id, the tick, 0),
/// so no draw depends on the order of armies in a scenario or on armies elsewhere.
/// </para>
/// </remarks>
internal sealed class Battles
{
    private static readonly RandomStream CasualtyStream = RandomStream.Named("battle casualties");

    private readonly List<Battle> _ongoing = [];
    private readonly Dictionary<string, (int Tick, IReadOnlyList<Side> Sides)> _lastRounds = new(StringComparer.Ordinal);
    private int? _lastRoundOn;

    /// <summary>The battle being fought at <paramref name="place"/>, or null if there is none.</summary>
    public Battle? At(string place) => _ongoing.Find(b => string.Equals(b.Place, place, StringComparison.Ordinal));

    /// <summary>
    /// Whether a battle is being fought at <paramref name="place"/> on <paramref name="tick"/>: one is going on there, or
    /// a round was fought there on that tick, even if it ended the battle.
    /// </summary>
    public bool IsFoughtAt(string place, int tick) =>
        At(place) is not null || (_lastRounds.TryGetValue(place, out var last) && last.Tick == tick);

    /// <summary>Whether a round was fought anywhere on <paramref name="tick"/>, the last that rounds were settled for.</summary>
    public bool WereAnyFoughtOn(int tick) => _lastRoundOn == tick;

    /// <summary>
    /// The sides that fought the round at <paramref name="place"/> on <paramref name="tick"/>, in declaration order: those
    /// with an army there and a side hostile to them beside it as the round began. None if no round was fought there then.
    /// </summary>
    public IReadOnlyList<Side> SidesThatFought(string place, int tick) =>
        _lastRounds.TryGetValue(place, out var last) && last.Tick == tick ? last.Sides : [];

    /// <summary>
    /// Fights the tick's rounds: every place where armies of hostile sides stand fights one, beginning a battle there if
    /// none was going on, and armies whose morale broke in it retreat or rout. A battle ends once no two hostile sides have
    /// armies left at its place, whether through the round or because armies have marched away or are no longer of their
    /// side. Changes the armies' strength, morale and position, and takes the destroyed and routed out of the run. The places'
    /// owners tell whose garrison each place's fortifications protect, and where broken armies would rather go.
    /// </summary>
    /// <returns>What happened, place by place in map order.</returns>
    public List<BattleEvent> OneTick(TickContext now)
    {
        var events = new List<BattleEvent>();
        var map = now.Scenario.Map;
        var places = _ongoing.Count == 0 ? now.Armies.Contested : WithThoseOfBattles(now.Armies.Contested, map);
        foreach (int index in places)
        {
            string place = map.Places[index].Id;
            var battle = At(place);
            if (!AreAtBattle(place, now.Armies, now.Dispositions))
            {
                if (battle is not null)
                {
                    End(battle, events);
                }

                continue;
            }

            battle = Fight(battle, place, now, events);
            if (!AreAtBattle(place, now.Armies, now.Dispositions))
            {
                End(battle, events);
            }
        }

        return events;
    }

    /// <summary>
    /// Fights the tick's round at <paramref name="place"/>, where the battle <paramref name="ongoing"/> is going on, or one
    /// begins if it is null.
    /// </summary>
    /// <returns>The battle after the round.</returns>
    private Battle Fight(Battle? ongoing, string place, TickContext now, List<BattleEvent> events)
    {
        List<Army> present = [.. now.Armies.At(place)];
        var fronts = FrontsOf(present, now.Dispositions);
        var battle = ongoing ?? new Battle(
            place, 0, ImmutableSortedDictionary.Create<string, int>(StringComparer.Ordinal), ImmutableSortedSet.Create<string>(StringComparer.Ordinal));
        battle = battle with { Factions = WithThoseThere(battle.Factions, place, present, fronts, now) };
        if (ongoing is null)
        {
            events.Add(new BattleBegan(battle));
            _ongoing.Add(battle);
        }

        _lastRoundOn = now.Tick;
        _lastRounds[place] = (now.Tick, fronts.FindAll(f => f.Hostile.Count > 0).ConvertAll(f => f.Side));
        List<Army> broken = [];
        battle = Round(battle with { Rounds = battle.Rounds + 1 }, fronts, now, events, broken);
        Break(battle, broken, now, events);
        _ongoing[_ongoing.FindIndex(b => string.Equals(b.Place, place, StringComparison.Ordinal))] = battle;
        return battle;
    }

    /// <summary><paramref name="contested"/> and the places of the battles that are going on, by their indexes in the map's order.</summary>
    private List<int> WithThoseOfBattles(List<int> contested, Map map) =>
        [.. contested.Concat(_ongoing.Select(b => map.IndexOfPlace(b.Place))).Distinct().Order()];

    /// <summary>
    /// The fronts of a battle, one for each declared side with armies among <paramref name="present"/>, in declaration order,
    /// with none of its characters' leadership yet.
    /// </summary>
    private static List<Front> FrontsOf(List<Army> present, FactionDispositions sides)
    {
        List<Front> fronts = [];
        for (int i = 0; i < sides.Declared.Count; i++)
        {
            var front = new Front(sides.Declared[i]);
            foreach (var army in present)
            {
                if (sides.SideOf(army) == front.Side)
                {
                    front.Armies.Add(army);
                    front.Strength += EffectiveStrength(army);
                }
            }

            if (front.Armies.Count == 0)
            {
                continue;
            }

            foreach (var other in fronts)
            {
                if (sides.AreHostile(other.Side, front.Side))
                {
                    other.Hostile.Add(front);
                    front.Hostile.Add(other);
                }
            }

            fronts.Add(front);
        }

        return fronts;
    }

    /// <summary>
    /// <paramref name="factions"/>, who know of the battle at <paramref name="place"/>, with those of the armies and of the
    /// characters who act there. Gives each of <paramref name="fronts"/> the best leadership among those of its side.
    /// </summary>
    private static ImmutableSortedSet<string> WithThoseThere(
        ImmutableSortedSet<string> factions, string place, List<Army> present, List<Front> fronts, TickContext now)
    {
        foreach (var army in present)
        {
            factions = factions.Add(army.Faction);
        }

        foreach (var company in now.Companies.At(place))
        {
            for (int m = 0; m < company.Members.Count; m++)
            {
                string member = company.Members[m];
                if (!now.States.Acts(member))
                {
                    continue;
                }

                if (now.States.FactionOf(member) is { } faction)
                {
                    factions = factions.Add(faction);
                }

                var side = now.States.SideOf(member);
                foreach (var front in fronts)
                {
                    if (front.Side == side)
                    {
                        front.Leadership = Math.Max(front.Leadership, now.Scenario.Character(member).Ratings.Leadership);
                    }
                }
            }
        }

        return factions;
    }

    /// <summary>
    /// Ends every battle that is no longer being fought because armies left it since the day's rounds, as when an anchor
    /// removes one side's last army there, or because a faction changed side or two sides made peace: no two hostile sides
    /// have armies left at its place, each army on the side <paramref name="sides"/> gives it now, as hostile as they are
    /// now.
    /// </summary>
    /// <returns>The battles that ended, in map order.</returns>
    public List<BattleEvent> EndOver(ArmyList armies, FactionDispositions sides, Scenario scenario)
    {
        var events = new List<BattleEvent>();
        if (_ongoing.Count == 0)
        {
            return events;
        }

        foreach (string place in scenario.Map.InOrder(_ongoing.Select(b => b.Place)))
        {
            if (At(place) is { } battle && !AreAtBattle(place, armies, sides))
            {
                End(battle, events);
            }
        }

        return events;
    }

    /// <summary>
    /// Fights one round at <paramref name="battle"/>'s place between <paramref name="fronts"/>, as they stand before it,
    /// changing the armies and adding the destroyed to <paramref name="events"/>. The garrison, if any, is protected by the
    /// place's fortifications.
    /// </summary>
    /// <param name="broken">Takes the armies whose morale has broken, as the round left them, front by front.</param>
    /// <returns>The battle after the round.</returns>
    private static Battle Round(Battle battle, List<Front> fronts, TickContext now, List<BattleEvent> events, List<Army> broken)
    {
        var (armies, rules, random) = (now.Armies, now.Scenario.Battles, now.Random);
        double protection = now.Scenario.ProtectionAt(battle.Place);
        var garrison = now.Owners.SideOf(battle.Place);
        var losses = battle.Losses;
        foreach (var front in fronts)
        {
            double inflicted = 0;
            foreach (var enemy in front.Hostile)
            {
                double led = 1 + (rules.LeadershipBonus * enemy.Leadership);
                double strike = enemy.Strength * led * rules.CasualtyRate / (front.Side == garrison ? protection : 1);
                inflicted += strike * ShareOfStrike(front, enemy);
            }

            int strength = 0;
            foreach (var army in front.Armies)
            {
                strength += army.Strength;
            }

            int lost = battle.LossesOf(front.Side);
            foreach (var army in front.Armies)
            {
                double share = strength > 0 ? (double)army.Strength / strength : 0;
                double noise = Math.Max(0, 1 + (rules.Noise * random.Normal(new DrawKey(CasualtyStream, random.KeyOf(army.Id), (ulong)now.Tick, 0))));
                int casualties = (int)Math.Min(army.Strength, Math.Round(inflicted * share * noise, MidpointRounding.AwayFromZero));
                lost += casualties;
                int index = armies.IndexWithId(army.Id);
                double moraleLost = rules.MoraleLoss * casualties / army.Strength;
                var after = army with
                {
                    Strength = army.Strength - casualties,
                    Morale = Math.Max(Army.LowestMorale, army.Morale - moraleLost),
                };
                if (after.Strength == 0)
                {
                    armies.RemoveAt(index);
                    events.Add(new ArmyDestroyed(battle, after));
                    continue;
                }

                armies[index] = after;
                if (after.Morale < rules.BreakThreshold)
                {
                    broken.Add(after);
                }
            }

            losses = losses.SetItem(front.Side.Id, lost);
        }

        return battle with { Losses = losses };
    }

    /// <summary>
    /// The share of <paramref name="striker"/>'s strike aimed at <paramref name="target"/>: the target's effective strength out of
    /// all the effective strength of the fronts hostile to the striker, or an even share if none of them has any. With only one
    /// such front, it is 1, so the strike stands as it was.
    /// </summary>
    private static double ShareOfStrike(Front target, Front striker)
    {
        double total = 0;
        foreach (var front in striker.Hostile)
        {
            total += front.Strength;
        }

        return total > 0 ? target.Strength / total : 1.0 / striker.Hostile.Count;
    }

    /// <summary>
    /// Sends every one of <paramref name="broken"/>, the armies at <paramref name="battle"/>'s place whose morale has broken, off
    /// along a route, or routs it, adding what happened to <paramref name="events"/>.
    /// </summary>
    private static void Break(Battle battle, List<Army> broken, TickContext now, List<BattleEvent> events)
    {
        var armies = now.Armies;
        foreach (var army in broken)
        {
            int index = armies.IndexWithId(army.Id);
            var route = army.Morale < now.Scenario.Battles.RoutThreshold
                ? null
                : RetreatRoute(army, battle.Place, armies, now.Owners, now.Dispositions, now.Scenario);
            if (route is null)
            {
                armies.RemoveAt(index);
                events.Add(new ArmyRouted(battle, army));
                continue;
            }

            string to = route.OtherEnd(battle.Place);
            armies[index] = army with { Position = new OnRoute(route.Id, battle.Place, to, 0) };
            events.Add(new ArmyRetreated(battle, army, to));
        }
    }

    /// <summary>
    /// The route <paramref name="army"/> retreats along from <paramref name="place"/>: one to an adjacent place where no
    /// army of a side hostile to it stands, one its side owns first, then the shortest, then the first on the map. Null if
    /// there is none.
    /// </summary>
    private static Route? RetreatRoute(Army army, string place, ArmyList armies, PlaceOwners owners, FactionDispositions sides, Scenario scenario)
    {
        var side = sides.SideOf(army);
        return scenario.Map.RoutesFrom(place)
            .Where(r => !sides.AreAnyHostile(armies.SidesAt(r.OtherEnd(place)), [side]))
            .OrderBy(r => owners.SideOf(r.OtherEnd(place)) == side ? 0 : 1)
            .ThenBy(r => r.TravelDays)
            .FirstOrDefault();
    }

    /// <summary>How hard <paramref name="army"/> strikes: its strength, scaled by its morale. A side's is the sum of its armies'.</summary>
    internal static double EffectiveStrength(Army army) => army.Strength * army.Morale / Army.HighestMorale;

    /// <summary>
    /// What <paramref name="place"/>'s fortifications divide <paramref name="side"/>'s harm by: 1 plus the fortifications
    /// factor times the fortifications if <paramref name="side"/> garrisons it, and 1 otherwise.
    /// </summary>
    /// <remarks>
    /// The side whose armies garrison a place is its owner's as it is now (<see cref="PlaceOwners.SideOf"/>). A neutral
    /// owner's side fights no one, so its fortifications protect no one.
    /// </remarks>
    internal static double ProtectionOf(string place, Side side, PlaceOwners owners, Scenario scenario) =>
        owners.SideOf(place) == side ? scenario.ProtectionAt(place) : 1;

    private void End(Battle battle, List<BattleEvent> events)
    {
        _ongoing.RemoveAll(b => string.Equals(b.Place, battle.Place, StringComparison.Ordinal));
        events.Add(new BattleEnded(battle));
    }

    /// <summary>Whether armies of two sides hostile to each other now stand at <paramref name="place"/>.</summary>
    private static bool AreAtBattle(string place, ArmyList armies, FactionDispositions sides) =>
        armies.SidesAt(place) is { Count: > 1 } standing && sides.AreAnyHostile(standing, standing);

    /// <summary>One side at a battle, as a round begins.</summary>
    private sealed class Front(Side side)
    {
        public Side Side => side;

        /// <summary>Its armies there, in their order.</summary>
        public List<Army> Armies { get; } = [];

        /// <summary>Its effective strength.</summary>
        public double Strength { get; set; }

        /// <summary>The best leadership among its characters there who act, its army leaders among them, or 0 if it has none there.</summary>
        public int Leadership { get; set; }

        /// <summary>The fronts hostile to it, in declaration order: none for an ally standing by with no enemy of its own there.</summary>
        public List<Front> Hostile { get; } = [];
    }
}
