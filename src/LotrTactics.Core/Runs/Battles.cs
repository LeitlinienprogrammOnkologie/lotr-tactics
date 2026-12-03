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

    /// <summary>The battle being fought at <paramref name="place"/>, or null if there is none.</summary>
    public Battle? At(string place) => _ongoing.Find(b => string.Equals(b.Place, place, StringComparison.Ordinal));

    /// <summary>
    /// Whether a battle is being fought at <paramref name="place"/> on <paramref name="tick"/>: one is going on there, or
    /// a round was fought there on that tick, even if it ended the battle.
    /// </summary>
    public bool IsFoughtAt(string place, int tick) =>
        At(place) is not null || (_lastRounds.TryGetValue(place, out var last) && last.Tick == tick);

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
    /// side. Changes <paramref name="armies"/>' strength, morale and position, and takes the destroyed and routed out of
    /// it. <paramref name="owners"/> tells whose garrison each place's fortifications protect, and where broken armies
    /// would rather go, and <paramref name="sides"/> each army's side.
    /// </summary>
    /// <param name="leadership">
    /// The best leadership among the active characters of a side at a place, its army leaders among them, or 0 if it has
    /// none there.
    /// </param>
    /// <param name="witnesses">The factions of the active characters at a place, who know of a battle there too.</param>
    /// <returns>What happened, place by place in map order.</returns>
    public List<BattleEvent> OneTick(
        ArmyList armies,
        PlaceOwners owners,
        FactionDispositions sides,
        Scenario scenario,
        KeyedRandom random,
        int tick,
        Func<string, Side, int> leadership,
        Func<string, IEnumerable<string>> witnesses)
    {
        var events = new List<BattleEvent>();
        IReadOnlyList<int> places = _ongoing.Count == 0
            ? armies.Contested
            : [.. armies.Contested.Concat(_ongoing.Select(b => scenario.Map.IndexOfPlace(b.Place))).Distinct().Order()];
        foreach (string place in places.Select(p => scenario.Map.Places[p].Id))
        {
            var battle = At(place);
            if (!AreAtBattle(place, armies, sides))
            {
                if (battle is not null)
                {
                    End(battle, events);
                }

                continue;
            }

            var present = ArmiesAt(place, armies);
            if (battle is null)
            {
                battle = new Battle(
                    place, 0, ImmutableSortedDictionary.Create<string, int>(StringComparer.Ordinal), ImmutableSortedSet.Create<string>(StringComparer.Ordinal));
                _ongoing.Add(battle);
                events.Add(new BattleBegan(battle with { Factions = FactionsOf(present).Union(witnesses(place)) }));
            }

            _lastRounds[place] = (tick, Fighting(present, sides));
            battle = battle with { Factions = battle.Factions.Union(witnesses(place)) };

            battle = Round(battle, present, armies, owners.SideOf(place), sides, scenario, random, tick, events, leadership);
            Break(battle, armies, owners, sides, scenario, events);
            _ongoing[_ongoing.FindIndex(b => string.Equals(b.Place, place, StringComparison.Ordinal))] = battle;
            if (!AreAtBattle(place, armies, sides))
            {
                End(battle, events);
            }
        }

        return events;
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
    /// Fights one round at <paramref name="battle"/>'s place between <paramref name="present"/>, the armies there as they
    /// stand before it, changing them in <paramref name="armies"/> and adding the destroyed to <paramref name="events"/>.
    /// The armies of <paramref name="garrison"/>, if any, are protected by the place's fortifications.
    /// </summary>
    /// <returns>The battle after the round.</returns>
    private static Battle Round(
        Battle battle,
        List<Army> present,
        ArmyList armies,
        Side? garrison,
        FactionDispositions sides,
        Scenario scenario,
        KeyedRandom random,
        int tick,
        List<BattleEvent> events,
        Func<string, Side, int> leadership)
    {
        var rules = scenario.Battles;
        double protection = scenario.ProtectionAt(battle.Place);
        var armiesOn = sides.Declared.ToDictionary(side => side, side => present.Where(a => sides.SideOf(a) == side).ToList());
        var effective = sides.Declared.ToDictionary(side => side, side => EffectiveStrength(armiesOn[side]));
        var losses = sides.Declared.ToDictionary(side => side, _ => 0);
        battle = battle with { Rounds = battle.Rounds + 1, Factions = battle.Factions.Union(FactionsOf(present)) };
        foreach (var side in sides.Declared)
        {
            var own = armiesOn[side];
            if (own.Count == 0)
            {
                continue;
            }

            double inflicted = 0;
            foreach (var enemy in sides.HostileTo(side).Where(enemy => armiesOn[enemy].Count > 0))
            {
                double led = 1 + (rules.LeadershipBonus * leadership(battle.Place, enemy));
                double strike = effective[enemy] * led * rules.CasualtyRate / (side == garrison ? protection : 1);
                inflicted += strike * ShareOfStrike(side, enemy);
            }

            int strength = own.Sum(a => a.Strength);
            foreach (var army in own)
            {
                double share = strength > 0 ? (double)army.Strength / strength : 0;
                double noise = Math.Max(0, 1 + (rules.Noise * random.Normal(new DrawKey(CasualtyStream, random.KeyOf(army.Id), (ulong)tick, 0))));
                int casualties = (int)Math.Min(army.Strength, Math.Round(inflicted * share * noise, MidpointRounding.AwayFromZero));
                losses[side] += casualties;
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
            }
        }

        return battle with { Losses = battle.Losses.SetItems(sides.Declared.Select(side => KeyValuePair.Create(side.Id, battle.LossesOf(side) + losses[side]))) };

        // The share of the striker's strike aimed at the target: the target's effective strength out of all the effective
        // strength of the sides hostile to the striker present, or an even share if none of them has any. With only one
        // such side, it is 1, so the strike stands as it was.
        double ShareOfStrike(Side target, Side striker)
        {
            var targets = sides.HostileTo(striker).Where(t => armiesOn[t].Count > 0).ToList();
            double total = targets.Sum(t => effective[t]);
            return total > 0 ? effective[target] / total : 1.0 / targets.Count;
        }
    }

    /// <summary>
    /// Sends every army at <paramref name="battle"/>'s place whose morale has broken off along a route, or routs it,
    /// changing <paramref name="armies"/> and adding what happened to <paramref name="events"/>.
    /// </summary>
    private static void Break(Battle battle, ArmyList armies, PlaceOwners owners, FactionDispositions sides, Scenario scenario, List<BattleEvent> events)
    {
        var rules = scenario.Battles;
        var present = ArmiesAt(battle.Place, armies);
        var broken = sides.Declared
            .SelectMany(side => present.Where(a => sides.SideOf(a) == side))
            .Where(a => a.Morale < rules.BreakThreshold)
            .ToList();
        foreach (var army in broken)
        {
            int index = armies.IndexWithId(army.Id);
            var route = army.Morale < rules.RoutThreshold ? null : RetreatRoute(army, battle.Place, armies, owners, sides, scenario);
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
            .Where(r => !ArmiesAt(r.OtherEnd(place), armies).Any(a => sides.AreHostile(sides.SideOf(a), side)))
            .OrderBy(r => owners.SideOf(r.OtherEnd(place)) == side ? 0 : 1)
            .ThenBy(r => r.TravelDays)
            .FirstOrDefault();
    }

    /// <summary>How hard <paramref name="side"/>, one side's armies at a battle, strike: their strength, each scaled by its morale.</summary>
    internal static double EffectiveStrength(List<Army> side) =>
        side.Sum(a => a.Strength * a.Morale / Army.HighestMorale);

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

    /// <summary>The sides of <paramref name="present"/>, the armies at one place, that fight there, in declaration order.</summary>
    private static List<Side> Fighting(List<Army> present, FactionDispositions sides)
    {
        var standing = sides.Declared.Where(side => present.Exists(a => sides.SideOf(a) == side)).ToList();
        return standing.FindAll(side => standing.Exists(other => sides.AreHostile(side, other)));
    }

    private static List<Army> ArmiesAt(string place, ArmyList armies) => [.. armies.At(place)];

    private static ImmutableSortedSet<string> FactionsOf(List<Army> armies) =>
        armies.Select(a => a.Faction).ToImmutableSortedSet(StringComparer.Ordinal);
}
