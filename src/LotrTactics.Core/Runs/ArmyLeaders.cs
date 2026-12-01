using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>An army's leader no longer led it, so it lost morale and went on without one.</summary>
/// <param name="Army">The army as it stands after losing its leader.</param>
/// <param name="Leader">The id of the character who led it.</param>
internal sealed record LeaderLost(Army Army, string Leader);

/// <summary>
/// Army leaders (spec "World model additions"; design §5, §9). A leader leads their army while they act for the army's
/// side. Every character who is not killed stays in exactly one company, so the leader marches with the army by their
/// company marching with it: it makes no way of its own and stands wherever the army stands, and anyone travelling with
/// the leader, a captive among them, goes too. Once the leader no longer leads (killed, subdued, given up or switched
/// side), the army loses <see cref="BattleRules.LeaderlessMoraleLoss"/> and goes on without a leader, and their company,
/// if any is left, travels by its own goals again from where it stands.
/// </summary>
/// <remarks>
/// A company with the leaders of two armies, which only an anchor bringing them together can make, marches with the
/// first of the armies in the order they stand.
/// </remarks>
internal static class ArmyLeaders
{
    /// <summary>Whether <paramref name="army"/>'s leader leads it now: it has one, and they act for its side.</summary>
    public static bool IsLed(Army army, CharacterStates states, Scenario scenario) =>
        army.Leader is { } leader && states.Acts(leader) && states.SideOf(leader) == Battles.SideOf(army, scenario);

    /// <summary>The army <paramref name="company"/> marches with, its leader travelling in it, or null if none.</summary>
    public static Army? MarchedWith(Company company, IReadOnlyList<Army> armies, CharacterStates states, Scenario scenario) =>
        armies.FirstOrDefault(a => IsLed(a, states, scenario) && company.Has(a.Leader!));

    /// <summary>Puts the company of every army's leader where the army stands now.</summary>
    public static void Follow(List<Company> companies, IReadOnlyList<Army> armies, CharacterStates states, Scenario scenario)
    {
        foreach (var army in armies)
        {
            if (!IsLed(army, states, scenario))
            {
                continue;
            }

            int index = companies.IndexOfCompanyOf(army.Leader!);
            if (string.Equals(MarchedWith(companies[index], armies, states, scenario)?.Id, army.Id, StringComparison.Ordinal))
            {
                companies[index] = companies[index] with { Position = PositionOf(army) };
            }
        }
    }

    /// <summary>
    /// <paramref name="army"/>, which an anchor adds, as it joins the run: led by its leader if they lead it now, whose
    /// company then comes to the army's place, or otherwise with no leader.
    /// </summary>
    public static Army Joining(Army army, List<Company> companies, CharacterStates states, Scenario scenario)
    {
        if (army.Leader is null)
        {
            return army;
        }

        if (!IsLed(army, states, scenario))
        {
            return army with { Leader = null };
        }

        int index = companies.IndexOfCompanyOf(army.Leader);
        companies[index] = companies[index] with { Position = PositionOf(army) };
        return army;
    }

    /// <summary>
    /// Takes the leader from every army in <paramref name="armies"/> whose leader no longer leads it, at a cost of
    /// <see cref="BattleRules.LeaderlessMoraleLoss"/> morale, never below <see cref="Army.LowestMorale"/>.
    /// </summary>
    /// <returns>The armies that lost their leader, in the order they stand.</returns>
    public static List<LeaderLost> SettleLeaderless(List<Army> armies, CharacterStates states, Scenario scenario)
    {
        var lost = new List<LeaderLost>();
        for (int i = 0; i < armies.Count; i++)
        {
            var army = armies[i];
            if (army.Leader is not { } leader || IsLed(army, states, scenario))
            {
                continue;
            }

            armies[i] = army with
            {
                Leader = null,
                Morale = Math.Max(Army.LowestMorale, army.Morale - scenario.Battles.LeaderlessMoraleLoss),
            };
            lost.Add(new LeaderLost(armies[i], leader));
        }

        return lost;
    }

    /// <summary>
    /// Where a company marching with <paramref name="army"/> stands: where the army does, counting the days on a route
    /// in the route's travel days, as a company does, rather than in days marched.
    /// </summary>
    private static Position PositionOf(Army army) =>
        army.Position is OnRoute on ? on with { DaysTravelled = on.DaysTravelled / army.MarchPace } : army.Position;
}
