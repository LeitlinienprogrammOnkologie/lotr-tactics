using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Who owns each place in a run (design §5): at first, the owners the scenario gives
/// (<see cref="Scenario.Places"/>). A place the scenario gives no owner has none.
/// </summary>
internal sealed class PlaceOwners
{
    private readonly Scenario _scenario;
    private readonly Dictionary<string, string?> _owners = new(StringComparer.Ordinal);

    public PlaceOwners(Scenario scenario)
    {
        _scenario = scenario;
        foreach (var place in scenario.Places)
        {
            _owners[place.Place] = place.Owner;
        }
    }

    /// <summary>The id of the faction that owns <paramref name="place"/>, or null if no one does.</summary>
    /// <exception cref="KeyNotFoundException">The scenario's map has no place with this id.</exception>
    public string? Of(string place) =>
        _owners.TryGetValue(place, out string? owner) ? owner
        : _scenario.Map.HasPlace(place) ? null
        : throw new KeyNotFoundException($"The map has no place '{place}'.");

    /// <summary>
    /// Whether <paramref name="place"/> is owned by the faction with the id <paramref name="faction"/>, or, if that is
    /// null, by a faction on <paramref name="side"/>. A place no one owns is owned by no faction and no side.
    /// </summary>
    public bool IsOwnedBy(string place, string? faction, Side? side) =>
        Of(place) is { } owner
        && (faction is not null
            ? string.Equals(owner, faction, StringComparison.Ordinal)
            : Dispositions.SideOf(_scenario.Factions.First(f => string.Equals(f.Id, owner, StringComparison.Ordinal)).Disposition) == side);

    /// <summary>Gives <paramref name="place"/> to the faction with the id <paramref name="faction"/>: the one way an owner changes, a capture.</summary>
    public void Change(string place, string faction) => _owners[place] = faction;
}
