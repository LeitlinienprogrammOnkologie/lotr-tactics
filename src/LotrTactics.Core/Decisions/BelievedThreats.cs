using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Decisions;

/// <summary>Armies believed at one place that outnumber an army together.</summary>
/// <param name="DaysTo">The travel days to where they are believed to be.</param>
/// <param name="Advantage">The share by which they outnumber it, more than 0.</param>
internal readonly record struct Threat(CostsToPlace DaysTo, double Advantage);

/// <summary>
/// The hostile armies each faction believes in, as its armies decide on one day (<see cref="ArmyDecisions"/>). How strong
/// they are at each place is added up once for a faction, for all its armies: no belief and no side changes while armies
/// decide.
/// </summary>
internal sealed class BelievedThreats(DecisionContext context)
{
    private static readonly List<Threat> None = [];

    private readonly Dictionary<string, List<(string Place, int Strength)>> _hostile = new(StringComparer.Ordinal);

    /// <summary>
    /// The armies that <paramref name="army"/>'s faction believes outnumber it, in the order of the ids of the places where
    /// it believes they are.
    /// </summary>
    public List<Threat> To(Army army)
    {
        int strength = Math.Max(army.Strength, 1);
        List<Threat>? threats = null;
        foreach (var (place, there) in HostileTo(army))
        {
            double advantage = (double)there / strength - 1;
            if (advantage > 0)
            {
                (threats ??= []).Add(new Threat(context.Scenario.Map.DaysTo(place), advantage));
            }
        }

        return threats ?? None;
    }

    private List<(string Place, int Strength)> HostileTo(Army army)
    {
        var beliefs = context.Beliefs.Of(army.Faction);
        if (beliefs.WhereIsArmy(army.Id) is not null)
        {
            return HostileStrengths(beliefs, except: army.Id);
        }

        if (!_hostile.TryGetValue(army.Faction, out var hostile))
        {
            hostile = HostileStrengths(beliefs, except: null);
            _hostile.Add(army.Faction, hostile);
        }

        return hostile;
    }

    /// <summary>How strong the hostile armies in <paramref name="beliefs"/> are together at each place, by place id in ordinal order.</summary>
    /// <param name="except">An army that is no threat, since it is the one that decides.</param>
    private List<(string Place, int Strength)> HostileStrengths(FactionBeliefs beliefs, string? except)
    {
        var strengths = new List<(string Place, int Strength)>();
        if (beliefs.Armies.Count == 0)
        {
            return strengths;
        }

        var side = context.SideOf(beliefs.Faction);
        foreach (var (army, belief) in beliefs.Armies)
        {
            if (string.Equals(army, except, StringComparison.Ordinal) || !context.AreHostile(side, context.SideOf(belief.Faction)))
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
}
