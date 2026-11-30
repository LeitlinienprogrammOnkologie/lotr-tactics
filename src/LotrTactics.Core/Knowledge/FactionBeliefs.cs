using System.Collections.Immutable;

namespace LotrTactics.Core.Knowledge;

/// <summary>
/// What one faction believes about where characters and companies are (design §6, ADR-0002). Its members share these
/// beliefs. They change only when the faction learns something, such as a sighting; otherwise they keep their last-known
/// positions while they age. Whatever a faction decides must read these, never the run's true positions.
/// Beliefs are immutable: learning gives new ones.
/// </summary>
public sealed class FactionBeliefs
{
    private static readonly ImmutableSortedDictionary<string, PositionBelief> Nothing =
        ImmutableSortedDictionary.Create<string, PositionBelief>(StringComparer.Ordinal);

    private readonly ImmutableSortedDictionary<string, PositionBelief> _characters;
    private readonly ImmutableSortedDictionary<string, PositionBelief> _companies;

    private FactionBeliefs(
        string faction, ImmutableSortedDictionary<string, PositionBelief> characters, ImmutableSortedDictionary<string, PositionBelief> companies)
    {
        Faction = faction;
        _characters = characters;
        _companies = companies;
    }

    /// <summary>The id of the faction that holds these beliefs.</summary>
    public string Faction { get; }

    /// <summary>Where the faction believes each character it has learned of is, by character id in ordinal order.</summary>
    public IReadOnlyDictionary<string, PositionBelief> Characters => _characters;

    /// <summary>Where the faction believes each company it has learned of is, by company id in ordinal order.</summary>
    public IReadOnlyDictionary<string, PositionBelief> Companies => _companies;

    /// <summary>The beliefs of a faction that has learned nothing yet.</summary>
    public static FactionBeliefs None(string faction)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(faction);
        return new FactionBeliefs(faction, Nothing, Nothing);
    }

    /// <summary>Where the faction believes <paramref name="character"/> is, or null if it has never learned.</summary>
    public PositionBelief? WhereIs(string character) => _characters.GetValueOrDefault(character);

    /// <summary>Where the faction believes <paramref name="company"/> is, or null if it has never learned.</summary>
    public PositionBelief? WhereIsCompany(string company) => _companies.GetValueOrDefault(company);

    /// <summary>
    /// These beliefs after learning <paramref name="sighting"/>: the company, and each character in it, was where it was
    /// seen on the sighting's tick. What the faction believed about them before is replaced.
    /// </summary>
    /// <exception cref="ArgumentException">The sighting belongs to another faction.</exception>
    public FactionBeliefs Learn(Sighting sighting)
    {
        ArgumentNullException.ThrowIfNull(sighting);
        if (!string.Equals(sighting.Faction, Faction, StringComparison.Ordinal))
        {
            throw new ArgumentException($"A sighting for the faction '{sighting.Faction}' cannot change the beliefs of '{Faction}'.", nameof(sighting));
        }

        var belief = new PositionBelief(sighting.Position, sighting.Tick, sighting.Date);
        return new FactionBeliefs(
            Faction,
            _characters.SetItems(sighting.Members.Select(member => KeyValuePair.Create(member, belief))),
            _companies.SetItem(sighting.Company, belief));
    }
}
