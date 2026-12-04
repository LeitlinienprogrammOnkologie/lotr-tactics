using System.Runtime.InteropServices;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Runs;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// A company or an army, as detection sees it: the factions it searches for, or whose enemies it hides from, the side each of
/// them is on, and how well it searches and hides. An army has no ratings of its own (<see cref="ArmyDetection"/>).
/// </summary>
internal sealed class CompanyOrArmy
{
    private readonly KeyedRandom _random;
    private ulong? _key;

    /// <param name="acting">What the company's members who act are together, or null for an army.</param>
    /// <param name="factions">The factions it searches for, or the army's.</param>
    public CompanyOrArmy(string id, ActingCompany? acting, IReadOnlyList<string> factions, FactionDispositions sides, KeyedRandom random)
    {
        Id = id;
        Acting = acting;
        Factions = [.. factions];
        Sides = new Side[Factions.Length];
        for (int i = 0; i < Sides.Length; i++)
        {
            Sides[i] = sides.SideOf(Factions[i]);
        }

        _random = random;
    }

    public string Id { get; }

    /// <summary>What the company's members who act are together, or null for an army.</summary>
    public ActingCompany? Acting { get; }

    public bool IsArmy => Acting is null;

    public string[] Factions { get; }

    /// <summary>The side each of <see cref="Factions"/> is on, in the same order.</summary>
    public Side[] Sides { get; }

    public int Perception => Acting?.Ratings.Perception ?? Ratings.Unrated;

    public int Stealth => Acting?.Ratings.Stealth ?? Ratings.Unrated;

    /// <summary>The word its id gives the key of a draw (<see cref="KeyedRandom.KeyOf"/>).</summary>
    public ulong Key => _key ??= _random.KeyOf(Id);

    /// <summary>The <see cref="CharacterStates.Version"/> it is known to be right at.</summary>
    public int AsOf { get; set; }
}

/// <summary>
/// The companies and armies of a run as detection sees them (<see cref="CompanyOrArmy"/>), made when one is first in sight of another
/// and kept from day to day while the states, sides and members they follow from stay the same.
/// </summary>
internal sealed class CompaniesAndArmies(CompanyList companies, ArmyList armies, CharacterStates states, FactionDispositions sides, KeyedRandom random)
{
    private readonly List<CompanyOrArmy?> _companies = [];
    private readonly List<CompanyOrArmy?> _armies = [];

    /// <summary>The company with the index <paramref name="index"/>, or the army with the index after those of the companies.</summary>
    public CompanyOrArmy At(int index) => index < companies.Count ? OfCompany(index) : OfArmy(index - companies.Count);

    private CompanyOrArmy OfCompany(int index)
    {
        var company = companies[index];
        ref var kept = ref Slot(_companies, index, companies.Count);
        if (kept is null || kept.AsOf != states.Version || !ReferenceEquals(kept.Id, company.Id) || !ReferenceEquals(kept.Acting!.Members, company.Members))
        {
            var acting = states.ActingIn(company);
            if (kept is null || !ReferenceEquals(kept.Acting, acting))
            {
                kept = new CompanyOrArmy(company.Id, acting, acting.Factions, sides, random);
            }

            kept.AsOf = states.Version;
        }

        return kept;
    }

    private CompanyOrArmy OfArmy(int index)
    {
        var army = armies[index];
        ref var kept = ref Slot(_armies, index, armies.Count);
        if (kept is null || kept.AsOf != states.Version || !ReferenceEquals(kept.Id, army.Id) || !ReferenceEquals(kept.Factions[0], army.Faction))
        {
            kept = new CompanyOrArmy(army.Id, null, [army.Faction], sides, random) { AsOf = states.Version };
        }

        return kept;
    }

    private static ref CompanyOrArmy? Slot(List<CompanyOrArmy?> list, int index, int count)
    {
        if (list.Count < count)
        {
            CollectionsMarshal.SetCount(list, count);
        }

        return ref CollectionsMarshal.AsSpan(list)[index];
    }
}
