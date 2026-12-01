using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Who owns each place in a run (design §5): at first, the owners the scenario gives
/// (<see cref="Scenario.Places"/>). A place the scenario gives no owner has none. A place goes with its owner, so it is
/// on the side its owner is on now (<see cref="FactionDispositions"/>).
/// </summary>
internal sealed class PlaceOwners
{
    private readonly Scenario _scenario;
    private readonly FactionDispositions _sides;
    private readonly Dictionary<string, string?> _owners = new(StringComparer.Ordinal);

    /// <param name="sides">Each faction's side as it is now, which the side of the places it owns follows.</param>
    public PlaceOwners(Scenario scenario, FactionDispositions sides)
    {
        _scenario = scenario;
        _sides = sides;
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
    /// The side <paramref name="place"/> is on now: its owner's, or null if no one owns it. Its fortifications shelter
    /// that side's armies and characters (design §9).
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario's map has no place with this id.</exception>
    public Side? SideOf(string place) => Of(place) is { } owner ? _sides.SideOf(owner) : null;

    /// <summary>Whether the owner of <paramref name="test"/>'s place passes it now, on the side its owner is on now.</summary>
    public bool Pass(OwnerTest test) => test.IsMetBy(Of(test.Place), _sides.SideOf);

    /// <summary>Gives <paramref name="place"/> to the faction with the id <paramref name="faction"/>: the one way an owner changes, a capture.</summary>
    public void Change(string place, string faction) => _owners[place] = faction;
}
