using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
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
/// the leader, a captive among them, goes too, but for the dominated, who stay where they are. Once the leader no longer leads (killed, subdued, given up or switched
/// side), the army loses <see cref="BattleRules.LeaderlessMoraleLoss"/> and goes on without a leader, and their company,
/// if any is left, travels by its own goals again from where it stands.
/// </summary>
/// <remarks>
/// A company can march with only one army. One with the leaders of two armies, which only an anchor bringing them
/// together can make, marches with the army that joined the run last, the last in the order they stand, as when an
/// anchor raises a new army under someone travelling with another army's leader. The other army's leader no longer leads
/// it, so it goes on without a leader.
/// </remarks>
internal static class ArmyLeaders
{
    /// <summary>
    /// Whether <paramref name="army"/>, one of <paramref name="armies"/>, is led now: it has a leader, who acts for its
    /// side, and whose company marches with it.
    /// </summary>
    public static bool IsLed(Army army, IReadOnlyList<Army> armies, IReadOnlyList<Company> companies, CharacterStates states, Scenario scenario) =>
        CanLead(army, states, scenario)
        && companies.CompanyOf(army.Leader!) is { } company
        && string.Equals(MarchedWith(company, armies, states, scenario)?.Id, army.Id, StringComparison.Ordinal);

    /// <summary>The army <paramref name="company"/> marches with, its leader travelling in it, or null if none.</summary>
    public static Army? MarchedWith(Company company, IReadOnlyList<Army> armies, CharacterStates states, Scenario scenario) =>
        armies.LastOrDefault(a => CanLead(a, states, scenario) && company.Has(a.Leader!));

    /// <summary>Puts the company of every army's leader where the army stands now.</summary>
    public static void Follow(List<Company> companies, IReadOnlyList<Army> armies, CharacterStates states, Scenario scenario)
    {
        foreach (var army in armies)
        {
            if (IsLed(army, armies, companies, states, scenario))
            {
                BringTo(army, companies, states, scenario);
            }
        }
    }

    /// <summary>
    /// <paramref name="army"/>, which an anchor adds, as it joins the run: led by its leader if they act for its side, whose
    /// company then comes to the army's place and marches with it from then on, it being the last to join, or otherwise
    /// with no leader.
    /// </summary>
    public static Army Joining(Army army, List<Company> companies, CharacterStates states, Scenario scenario)
    {
        if (army.Leader is null)
        {
            return army;
        }

        if (!CanLead(army, states, scenario))
        {
            return army with { Leader = null };
        }

        BringTo(army, companies, states, scenario);
        return army;
    }

    /// <summary>
    /// Puts the company of <paramref name="army"/>'s leader where the army stands. If that moves it, the dominated in it
    /// stay behind where it stood (<see cref="Domination.LeaveBehind"/>).
    /// </summary>
    private static void BringTo(Army army, List<Company> companies, CharacterStates states, Scenario scenario)
    {
        var position = army.PositionInTravelDays();
        int index = companies.IndexOfCompanyOf(army.Leader!);
        if (companies[index].Position != position)
        {
            Domination.LeaveBehind(companies, companies[index].Id, states, scenario);
            index = companies.IndexOfCompanyOf(army.Leader!);
        }

        companies[index] = companies[index] with { Position = position };
    }

    /// <summary>
    /// Takes the leader from every army in <paramref name="armies"/> whose leader no longer leads it, at a cost of
    /// <see cref="BattleRules.LeaderlessMoraleLoss"/> morale, never below <see cref="Army.LowestMorale"/>.
    /// </summary>
    /// <returns>The armies that lost their leader, in the order they stand.</returns>
    public static List<LeaderLost> SettleLeaderless(List<Army> armies, IReadOnlyList<Company> companies, CharacterStates states, Scenario scenario)
    {
        var lost = new List<LeaderLost>();
        for (int i = 0; i < armies.Count; i++)
        {
            var army = armies[i];
            if (army.Leader is not { } leader || IsLed(army, armies, companies, states, scenario))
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

    /// <summary>Whether <paramref name="army"/> has a leader who acts for its side, and so can lead it.</summary>
    private static bool CanLead(Army army, CharacterStates states, Scenario scenario) =>
        army.Leader is { } leader && states.Acts(leader) && states.SideOf(leader) == scenario.SideOf(army);
}
