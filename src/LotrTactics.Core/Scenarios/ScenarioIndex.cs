using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// What a scenario lists, filed by id, so that finding something takes no going through the list. If two have the same id,
/// which no scenario file can give, the first is found, as it would be in the list.
/// </summary>
internal sealed class ScenarioIndex
{
    private readonly IReadOnlyList<Character> _characterList;
    private readonly IReadOnlyList<Faction> _factionList;
    private readonly IReadOnlyList<Item> _itemList;
    private readonly IReadOnlyList<ScenarioPlace> _placeList;
    private readonly IReadOnlyList<Army> _armyList;
    private readonly IReadOnlyList<Anchor> _anchorList;
    private readonly Map _map;

    private readonly Dictionary<string, int> _characters = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _factions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Faction> _factionsOfMembers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Item> _items = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ScenarioPlace> _places = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Army> _armies = new(StringComparer.Ordinal);

    /// <summary>How each character weighs routes, in the scenario's order, once someone has asked.</summary>
    private readonly RouteWeights?[] _routeWeights;

    public ScenarioIndex(Scenario scenario)
    {
        _characterList = scenario.Characters;
        _factionList = scenario.Factions;
        _itemList = scenario.Items;
        _placeList = scenario.Places;
        _armyList = scenario.Armies;
        _anchorList = scenario.Anchors;
        _map = scenario.Map;
        _routeWeights = new RouteWeights?[_characterList.Count];
        for (int i = 0; i < _characterList.Count; i++)
        {
            _characters.TryAdd(_characterList[i].Id, i);
        }

        for (int i = 0; i < _factionList.Count; i++)
        {
            _factions.TryAdd(_factionList[i].Id, i);
            foreach (string member in _factionList[i].Members)
            {
                _factionsOfMembers.TryAdd(member, _factionList[i]);
            }
        }

        foreach (var item in _itemList)
        {
            _items.TryAdd(item.Id, item);
        }

        foreach (var place in _placeList)
        {
            _places.TryAdd(place.Place, place);
        }

        foreach (var army in scenario.FieldedArmies)
        {
            _armies.TryAdd(army.Id, army);
        }
    }

    /// <summary>Whether this files what <paramref name="scenario"/> lists, and not what one it was made from does.</summary>
    public bool IsOf(Scenario scenario) =>
        ReferenceEquals(_characterList, scenario.Characters)
        && ReferenceEquals(_factionList, scenario.Factions)
        && ReferenceEquals(_itemList, scenario.Items)
        && ReferenceEquals(_placeList, scenario.Places)
        && ReferenceEquals(_armyList, scenario.Armies)
        && ReferenceEquals(_anchorList, scenario.Anchors)
        && ReferenceEquals(_map, scenario.Map);

    public Character? Character(string id) => IndexOfCharacter(id) is var i and >= 0 ? _characterList[i] : null;

    /// <summary>Where the scenario lists the character with the id <paramref name="id"/>, or -1 if it has none.</summary>
    public int IndexOfCharacter(string id) => _characters.TryGetValue(id, out int index) ? index : -1;

    /// <summary>Where the scenario lists the faction with the id <paramref name="id"/>, or -1 if it has none.</summary>
    public int IndexOfFaction(string id) => _factions.TryGetValue(id, out int index) ? index : -1;

    /// <summary>
    /// How the character the scenario lists at <paramref name="index"/> weighs routes, one for all who weigh them alike. It
    /// follows from the scenario alone, so if two threads each make their own, either will do.
    /// </summary>
    public RouteWeights RouteWeightsOf(int index)
    {
        if (Volatile.Read(ref _routeWeights[index]) is not { } weights)
        {
            var who = _characterList[index];
            weights = Array.Find(_routeWeights, w => w?.AreThoseOf(who) == true) ?? new RouteWeights(_map, who);
            Volatile.Write(ref _routeWeights[index], weights);
        }

        return weights;
    }

    /// <summary>The first faction that has <paramref name="character"/> as a member, or null if they are factionless.</summary>
    public Faction? FactionOf(string character) => _factionsOfMembers.GetValueOrDefault(character);

    public Item? Item(string id) => _items.GetValueOrDefault(id);

    /// <summary>What the scenario says about the place <paramref name="id"/>, or null if it says nothing.</summary>
    public ScenarioPlace? Place(string id) => _places.GetValueOrDefault(id);

    /// <summary>The army with the id <paramref name="id"/> as the scenario or an anchor fields it, or null if neither does.</summary>
    public Army? FieldedArmy(string id) => _armies.GetValueOrDefault(id);

    /// <summary>
    /// Keeps a scenario's index once it has been made. It is worked out from the scenario alone, so it is the same whoever asks
    /// for it first, even two threads at once, and it says nothing about the scenario that its lists don't: any two are equal,
    /// and a copy of the scenario with another list makes its own.
    /// </summary>
    internal struct Memo : IEquatable<Memo>
    {
        private ScenarioIndex? _index;

        public ScenarioIndex Of(Scenario scenario)
        {
            if (Volatile.Read(ref _index) is { } made && made.IsOf(scenario))
            {
                return made;
            }

            var index = new ScenarioIndex(scenario);
            Volatile.Write(ref _index, index);
            return index;
        }

        public readonly bool Equals(Memo other) => true;

        public readonly override bool Equals(object? obj) => obj is Memo;

        public readonly override int GetHashCode() => 0;
    }
}
