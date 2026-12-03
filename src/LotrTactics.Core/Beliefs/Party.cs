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
internal sealed class Party
{
    private readonly KeyedRandom _random;
    private ulong? _key;

    /// <param name="acting">What the company's members who act are together, or null for an army.</param>
    /// <param name="factions">The factions it searches for, or the army's.</param>
    public Party(string id, ActingCompany? acting, IReadOnlyList<string> factions, FactionDispositions sides, KeyedRandom random)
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
/// The companies and armies of a run as detection sees them (<see cref="Party"/>), made when one is first in sight of another
/// and kept from day to day while the states, sides and members they follow from stay the same.
/// </summary>
internal sealed class Parties(CompanyList companies, ArmyList armies, CharacterStates states, FactionDispositions sides, KeyedRandom random)
{
    private readonly List<Party?> _companies = [];
    private readonly List<Party?> _armies = [];

    /// <summary>The company with the index <paramref name="index"/>, or the army with the index after those of the companies.</summary>
    public Party At(int index) => index < companies.Count ? OfCompany(index) : OfArmy(index - companies.Count);

    private Party OfCompany(int index)
    {
        var company = companies[index];
        ref var party = ref Slot(_companies, index, companies.Count);
        if (party is null || party.AsOf != states.Version || !ReferenceEquals(party.Id, company.Id) || !ReferenceEquals(party.Acting!.Members, company.Members))
        {
            var acting = states.ActingIn(company);
            if (party is null || !ReferenceEquals(party.Acting, acting))
            {
                party = new Party(company.Id, acting, acting.Factions, sides, random);
            }

            party.AsOf = states.Version;
        }

        return party;
    }

    private Party OfArmy(int index)
    {
        var army = armies[index];
        ref var party = ref Slot(_armies, index, armies.Count);
        if (party is null || party.AsOf != states.Version || !ReferenceEquals(party.Id, army.Id) || !ReferenceEquals(party.Factions[0], army.Faction))
        {
            party = new Party(army.Id, null, [army.Faction], sides, random) { AsOf = states.Version };
        }

        return party;
    }

    private static ref Party? Slot(List<Party?> parties, int index, int count)
    {
        if (parties.Count < count)
        {
            CollectionsMarshal.SetCount(parties, count);
        }

        return ref CollectionsMarshal.AsSpan(parties)[index];
    }
}
