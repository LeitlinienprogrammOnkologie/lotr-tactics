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

    /// <summary>Whether the owner of <paramref name="test"/>'s place passes it now.</summary>
    public bool Pass(OwnerTest test) => test.IsMetBy(Of(test.Place), _scenario.Factions);

    /// <summary>Gives <paramref name="place"/> to the faction with the id <paramref name="faction"/>: the one way an owner changes, a capture.</summary>
    public void Change(string place, string faction) => _owners[place] = faction;
}
