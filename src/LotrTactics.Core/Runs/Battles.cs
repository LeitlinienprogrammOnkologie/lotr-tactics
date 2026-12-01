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
/// <param name="Factions">The ids of the factions that have had an army or an active character at the place during the battle.</param>
internal sealed record Battle(string Place, int Rounds, int GoodLosses, int EvilLosses, ImmutableSortedSet<string> Factions)
{
    /// <summary>The troops <paramref name="side"/> has lost in the battle.</summary>
    public int LossesOf(Side side) => side == Side.Good ? GoodLosses : EvilLosses;
}

/// <summary>Something that happened in a battle that the chronicle tells of.</summary>
internal abstract record BattleEvent(Battle Battle);

/// <summary>Armies of the two sides have joined battle at the battle's place.</summary>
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

/// <summary>The battle is over: one side, or both, has no army left at the place.</summary>
internal sealed record BattleEnded(Battle Battle) : BattleEvent(Battle);

/// <summary>
/// The battles being fought in a run, and the one way they go on: a round a day (design §9, spec "Battles"). Armies of
/// opposite sides at the same place at the end of movement are at battle there, and fight one round each tick until one
/// side has no army left at the place. Armies on routes never fight, and neutral armies fight no one.
/// </summary>
/// <remarks>
/// <para>
/// In a round, each side's effective strength is its armies' strength, each scaled by its morale (out of
/// <see cref="Army.HighestMorale"/>), times 1 plus <see cref="BattleRules.LeadershipBonus"/> times the best leadership
/// among the side's active characters at the place, its army leaders among them (0 with none). Each side loses the
/// other side's effective strength times <see cref="BattleRules.CasualtyRate"/> in troops, shared among its armies by
/// their strength; each army's share is scaled by 1 plus <see cref="BattleRules.Noise"/> times a standard normal draw (never below 0), rounded to a whole
/// number, and capped at its strength. The garrison, the armies of the side of the place's owner at the time of the round,
/// have their share divided by 1 plus <see cref="BattleRules.FortificationsFactor"/> times the place's fortifications
/// before rounding, so a battle at a fortified place, a siege, lasts longer. Both sides' losses are settled against the armies as they stood before the round.
/// Each army then loses that share of its strength in morale, times <see cref="BattleRules.MoraleLoss"/>, never falling
/// below 0. An army brought to zero strength is destroyed and leaves the run.
/// </para>
/// <para>
/// After the round, an army whose morale is below <see cref="BattleRules.BreakThreshold"/> breaks. It retreats onto a
/// route from the place to an adjacent place where no army of the other side stands, preferring a place its own side
/// owns, then the shorter route, then the route listed first on the map; it is on that route from then on, out of the
/// battle, and marches on to its end. With no such route, or with morale below <see cref="BattleRules.RoutThreshold"/>,
/// it routs and leaves the run. Retreating is a rule of battle, not a decision, so it reads where the armies truly
/// stand. Armies break in the order they stand, the good side's first, and a retreat never depends on another army's.
/// </para>
/// <para>
/// Places are settled in map order, and at each the good side's armies, then the evil side's, in the order they stand.
/// The noise draws from the stream "battle casualties" at (the army's id, the tick, 0),
/// so no draw depends on the order of armies in a scenario or on armies elsewhere.
/// </para>
/// </remarks>
internal sealed class Battles
{
    private static readonly RandomStream CasualtyStream = RandomStream.Named("battle casualties");

    private readonly List<Battle> _ongoing = [];
    private readonly Dictionary<string, int> _lastRounds = new(StringComparer.Ordinal);

    /// <summary>The battle being fought at <paramref name="place"/>, or null if there is none.</summary>
    public Battle? At(string place) => _ongoing.Find(b => string.Equals(b.Place, place, StringComparison.Ordinal));

    /// <summary>
    /// Whether a battle is being fought at <paramref name="place"/> on <paramref name="tick"/>: one is going on there, or
    /// a round was fought there on that tick, even if it ended the battle.
    /// </summary>
    public bool IsFoughtAt(string place, int tick) =>
        At(place) is not null || (_lastRounds.TryGetValue(place, out int last) && last == tick);

    /// <summary>
    /// Fights the tick's rounds: every place where armies of opposite sides stand fights one, beginning a battle there if
    /// none was going on, and armies whose morale broke in it retreat or rout. A battle ends once one side has no army
    /// left at its place, whether through the round or because its armies have marched away. Changes
    /// <paramref name="armies"/>' strength, morale and position, and takes the destroyed and routed out of it.
    /// <paramref name="owners"/> tells whose garrison each place's fortifications protect, and where broken armies
    /// would rather go.
    /// </summary>
    /// <param name="leadership">
    /// The best leadership among the active characters of a side at a place, its army leaders among them, or 0 if it has
    /// none there.
    /// </param>
    /// <param name="witnesses">The factions of the active characters at a place, who know of a battle there too.</param>
    /// <returns>What happened, place by place in map order.</returns>
    public List<BattleEvent> OneTick(
        List<Army> armies,
        PlaceOwners owners,
        Scenario scenario,
        KeyedRandom random,
        int tick,
        Func<string, Side, int> leadership,
        Func<string, IEnumerable<string>> witnesses)
    {
        var events = new List<BattleEvent>();
        foreach (var place in scenario.Map.Places)
        {
            var battle = At(place.Id);
            var present = ArmiesAt(place.Id, armies);
            if (!AreAtBattle(present, scenario))
            {
                if (battle is not null)
                {
                    End(battle, events);
                }

                continue;
            }

            if (battle is null)
            {
                battle = new Battle(place.Id, 0, 0, 0, ImmutableSortedSet.Create<string>(StringComparer.Ordinal));
                _ongoing.Add(battle);
                events.Add(new BattleBegan(battle with { Factions = FactionsOf(present).Union(witnesses(place.Id)) }));
            }

            _lastRounds[place.Id] = tick;
            battle = battle with { Factions = battle.Factions.Union(witnesses(place.Id)) };

            battle = Round(battle, present, armies, GarrisonSideOf(place.Id, owners, scenario), scenario, random, tick, events, leadership);
            Break(battle, armies, owners, scenario, events);
            _ongoing[_ongoing.FindIndex(b => string.Equals(b.Place, place.Id, StringComparison.Ordinal))] = battle;
            if (!AreAtBattle(ArmiesAt(place.Id, armies), scenario))
            {
                End(battle, events);
            }
        }

        return events;
    }

    /// <summary>
    /// Ends every battle that is no longer being fought because armies left it since the day's rounds, as when an anchor
    /// removes one side's last army there: one side, or both, has no army left at its place.
    /// </summary>
    /// <returns>The battles that ended, in map order.</returns>
    public List<BattleEvent> EndOver(List<Army> armies, Scenario scenario)
    {
        var events = new List<BattleEvent>();
        foreach (var place in scenario.Map.Places)
        {
            if (At(place.Id) is { } battle && !AreAtBattle(ArmiesAt(place.Id, armies), scenario))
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
        List<Army> armies,
        Side? garrison,
        Scenario scenario,
        KeyedRandom random,
        int tick,
        List<BattleEvent> events,
        Func<string, Side, int> leadership)
    {
        var rules = scenario.Battles;
        double protection = 1 + (rules.FortificationsFactor * scenario.FortificationsOf(battle.Place));
        var sides = new Dictionary<Side, List<Army>>
        {
            [Side.Good] = [.. present.Where(a => SideOf(a, scenario) == Side.Good)],
            [Side.Evil] = [.. present.Where(a => SideOf(a, scenario) == Side.Evil)],
        };
        var losses = new Dictionary<Side, int> { [Side.Good] = 0, [Side.Evil] = 0 };
        battle = battle with { Rounds = battle.Rounds + 1, Factions = battle.Factions.Union(FactionsOf(present)) };
        foreach (var side in (Side[])[Side.Good, Side.Evil])
        {
            var own = sides[side];
            var enemy = side.Opposite();
            double led = 1 + (rules.LeadershipBonus * leadership(battle.Place, enemy));
            double inflicted = EffectiveStrength(sides[enemy]) * led * rules.CasualtyRate / (side == garrison ? protection : 1);
            int strength = own.Sum(a => a.Strength);
            foreach (var army in own)
            {
                double share = strength > 0 ? (double)army.Strength / strength : 0;
                double noise = Math.Max(0, 1 + (rules.Noise * random.Normal(new DrawKey(CasualtyStream, EntityKey.Of(army.Id), (ulong)tick, 0))));
                int casualties = (int)Math.Min(army.Strength, Math.Round(inflicted * share * noise, MidpointRounding.AwayFromZero));
                losses[side] += casualties;
                int index = armies.FindIndex(a => string.Equals(a.Id, army.Id, StringComparison.Ordinal));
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

        return battle with { GoodLosses = battle.GoodLosses + losses[Side.Good], EvilLosses = battle.EvilLosses + losses[Side.Evil] };
    }

    /// <summary>
    /// Sends every army at <paramref name="battle"/>'s place whose morale has broken off along a route, or routs it,
    /// changing <paramref name="armies"/> and adding what happened to <paramref name="events"/>.
    /// </summary>
    private static void Break(Battle battle, List<Army> armies, PlaceOwners owners, Scenario scenario, List<BattleEvent> events)
    {
        var rules = scenario.Battles;
        var present = ArmiesAt(battle.Place, armies);
        var broken = present.Where(a => SideOf(a, scenario) == Side.Good)
            .Concat(present.Where(a => SideOf(a, scenario) == Side.Evil))
            .Where(a => a.Morale < rules.BreakThreshold)
            .ToList();
        foreach (var army in broken)
        {
            int index = armies.FindIndex(a => string.Equals(a.Id, army.Id, StringComparison.Ordinal));
            var route = army.Morale < rules.RoutThreshold ? null : RetreatRoute(army, battle.Place, armies, owners, scenario);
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
    /// army of the other side stands, one its side owns first, then the shortest, then the first on the map. Null if
    /// there is none.
    /// </summary>
    private static Route? RetreatRoute(Army army, string place, List<Army> armies, PlaceOwners owners, Scenario scenario)
    {
        var side = SideOf(army, scenario);
        return scenario.Map.RoutesFrom(place)
            .Where(r => !ArmiesAt(r.OtherEnd(place), armies).Any(a => SideOf(a, scenario) == side.Opposite()))
            .OrderBy(r => GarrisonSideOf(r.OtherEnd(place), owners, scenario) == side ? 0 : 1)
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
    internal static double ProtectionOf(string place, Side side, PlaceOwners owners, Scenario scenario) =>
        GarrisonSideOf(place, owners, scenario) == side ? 1 + (scenario.Battles.FortificationsFactor * scenario.FortificationsOf(place)) : 1;

    /// <summary>
    /// The side whose armies garrison <paramref name="place"/>: its owner's, or null if no one owns it. A neutral owner's
    /// side fights no one, so its fortifications protect no one.
    /// </summary>
    private static Side? GarrisonSideOf(string place, PlaceOwners owners, Scenario scenario) =>
        owners.Of(place) is { } owner ? SideOfFaction(owner, scenario) : null;

    private void End(Battle battle, List<BattleEvent> events)
    {
        _ongoing.RemoveAll(b => string.Equals(b.Place, battle.Place, StringComparison.Ordinal));
        events.Add(new BattleEnded(battle));
    }

    /// <summary>Whether <paramref name="present"/>, the armies at one place, include armies of both sides.</summary>
    private static bool AreAtBattle(List<Army> present, Scenario scenario) =>
        present.Any(a => SideOf(a, scenario) == Side.Good) && present.Any(a => SideOf(a, scenario) == Side.Evil);

    private static List<Army> ArmiesAt(string place, List<Army> armies) =>
        [.. armies.Where(a => a.Position is AtPlace at && string.Equals(at.Place, place, StringComparison.Ordinal))];

    private static ImmutableSortedSet<string> FactionsOf(List<Army> armies) =>
        armies.Select(a => a.Faction).ToImmutableSortedSet(StringComparer.Ordinal);

    /// <summary>The side <paramref name="army"/> fights for: its faction's, from the faction's disposition.</summary>
    internal static Side SideOf(Army army, Scenario scenario) => SideOfFaction(army.Faction, scenario);

    /// <summary>The side the faction with the id <paramref name="faction"/> is on, from its disposition.</summary>
    private static Side SideOfFaction(string faction, Scenario scenario) =>
        Dispositions.SideOf(scenario.Factions.First(f => string.Equals(f.Id, faction, StringComparison.Ordinal)).Disposition);
}
