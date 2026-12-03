using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Decisions;

/// <summary>Armies believed at one place that outnumber an army together.</summary>
/// <param name="DaysTo">The travel days to where they are believed to be.</param>
/// <param name="Advantage">The share by which they outnumber it, more than 0.</param>
internal readonly record struct Threat(CostsToPlace DaysTo, double Advantage);

/// <summary>
/// The hostile armies each faction believes in, as its armies decide (<see cref="ArmyDecisions"/>), and what each army last
/// decided. How strong the hostile armies are at each place is added up once for a faction, for all its armies, and an army
/// decides again only once something it goes on has changed: the army itself, the hostile armies its faction believes in, who
/// owns a place, or which sides there are to fear. A run keeps one from day to day.
/// </summary>
internal sealed class BelievedThreats
{
    /// <summary>What an army goes on that fears no one, having no goals to weigh danger against.</summary>
    private static readonly List<(string Place, int Strength)> NoOne = [];

    private readonly Dictionary<string, Believed> _byFaction = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Decision> _decisions = new(StringComparer.Ordinal);
    private int _asOf;

    /// <summary>
    /// Forgets everything kept if <paramref name="changes"/>, how often a place has changed owner, a faction side or two sides
    /// hostility, is no longer what it was the last time. None of them changes while armies decide.
    /// </summary>
    public void MakeSureOf(int changes)
    {
        if (_asOf != changes)
        {
            _byFaction.Clear();
            _decisions.Clear();
            _asOf = changes;
        }
    }

    /// <summary>
    /// How strong the hostile armies <paramref name="army"/>'s faction believes in are together at each place, by place id in
    /// ordinal order. It is the same list while that stays the same.
    /// </summary>
    public List<(string Place, int Strength)> HostileTo(Army army, DecisionContext context)
    {
        if (army.Goals.Count == 0 || context.Scenario.Battles.ArmyCaution <= 0)
        {
            return NoOne;
        }

        var beliefs = context.Beliefs.Of(army.Faction);
        if (beliefs.WhereIsArmy(army.Id) is not null)
        {
            return HostileStrengths(beliefs, except: army.Id, context);
        }

        if (!_byFaction.TryGetValue(army.Faction, out var believed) || !ReferenceEquals(believed.Armies, beliefs.OfArmies))
        {
            _byFaction[army.Faction] = believed = new Believed(
                beliefs.OfArmies,
                believed is null ? HostileStrengths(beliefs, except: null, context)
                : AreAsThreatening(believed.Armies, beliefs.OfArmies) ? believed.Hostile
                : HostileStrengths(beliefs, except: null, context) is var hostile && believed.Hostile.SequenceEqual(hostile) ? believed.Hostile
                : hostile);
        }

        return believed.Hostile;
    }

    /// <summary>
    /// Whether what is believed of armies now is as much of a threat as what was believed <paramref name="before"/>, whatever
    /// side one is on: the same armies, seen since or not, making for the same places as strong as they were.
    /// </summary>
    private static bool AreAsThreatening(BeliefsById<ArmyBelief> before, BeliefsById<ArmyBelief> now)
    {
        if (before.Ids != now.Ids)
        {
            return false;
        }

        for (int i = 0; i < now.Count; i++)
        {
            var (was, belief) = (before.Beliefs[i], now.Beliefs[i]);
            if (!ReferenceEquals(was, belief)
                && !(was.Strength == belief.Strength
                    && string.Equals(was.Place, belief.Place, StringComparison.Ordinal)
                    && string.Equals(was.Faction, belief.Faction, StringComparison.Ordinal)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Those of <paramref name="hostile"/> (<see cref="HostileTo"/>) that outnumber <paramref name="army"/>, in their order.
    /// </summary>
    public static List<Threat> Outnumbering(Army army, List<(string Place, int Strength)> hostile, Map map)
    {
        int strength = Math.Max(army.Strength, 1);
        var threats = new List<Threat>();
        foreach (var (place, there) in hostile)
        {
            double advantage = (double)there / strength - 1;
            if (advantage > 0)
            {
                threats.Add(new Threat(map.DaysTo(place), advantage));
            }
        }

        return threats;
    }

    /// <summary>Whether what <paramref name="army"/> decided last still holds, fearing the same armies now.</summary>
    /// <param name="route">The route it decided to set out along, or null if it stays.</param>
    public bool StillHolds(Army army, DecisionContext context, out Route? route)
    {
        route = null;
        if (!_decisions.TryGetValue(army.Id, out var last) || !ReferenceEquals(last.Army, army))
        {
            return false;
        }

        var armies = context.Beliefs[last.Faction].OfArmies;
        if (!ReferenceEquals(last.Armies, armies))
        {
            if (!ReferenceEquals(last.Hostile, HostileTo(army, context)))
            {
                return false;
            }

            _decisions[army.Id] = last with { Armies = armies };
        }

        route = last.Route;
        return true;
    }

    /// <summary>Keeps what <paramref name="army"/> decided, fearing <paramref name="hostile"/> armies.</summary>
    public void Keep(Army army, List<(string Place, int Strength)> hostile, Route? route, DecisionContext context)
    {
        int faction = context.Beliefs.IndexOf(army.Faction);
        _decisions[army.Id] = new Decision(army, faction, context.Beliefs[faction].OfArmies, hostile, route);
    }

    /// <param name="except">An army that is no threat, since it is the one that decides.</param>
    private static List<(string Place, int Strength)> HostileStrengths(FactionBeliefs beliefs, string? except, DecisionContext context)
    {
        var armies = beliefs.OfArmies;
        if (armies.Count == 0)
        {
            return NoOne;
        }

        var strengths = new List<(string Place, int Strength)>();
        var side = context.SideOf(beliefs.Faction);
        for (int k = 0; k < armies.Count; k++)
        {
            var belief = armies.Beliefs[k];
            if (string.Equals(armies.Ids[k], except, StringComparison.Ordinal) || !context.AreHostile(side, context.SideOf(belief.Faction)))
            {
                continue;
            }

            int i = 0;
            while (i < strengths.Count && string.CompareOrdinal(strengths[i].Place, belief.Place) < 0)
            {
                i++;
            }

            if (i < strengths.Count && string.Equals(strengths[i].Place, belief.Place, StringComparison.Ordinal))
            {
                strengths[i] = (belief.Place, checked(strengths[i].Strength + belief.Strength));
            }
            else
            {
                strengths.Insert(i, (belief.Place, belief.Strength));
            }
        }

        return strengths;
    }

    private sealed record Believed(BeliefsById<ArmyBelief> Armies, List<(string Place, int Strength)> Hostile);

    /// <param name="Faction">The index of the army's faction among the beliefs.</param>
    /// <param name="Armies">The armies the faction believed in when the decision was last known to hold.</param>
    private sealed record Decision(Army Army, int Faction, BeliefsById<ArmyBelief> Armies, List<(string Place, int Strength)> Hostile, Route? Route);
}
