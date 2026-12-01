using LotrTactics.Core.Armies;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// What the scenario says about places on its map, beyond the shared map (design §5, §13), optional:
/// <code>
/// "places": [ {
///   "place": "place-id",          // a place on the scenario's map, listed once
///   "owner": "faction-id",        // optional: the faction that owns it when a run starts; no one if left out
///   "fortifications": 2           // optional, 0 or more, 0 (an open place) if left out
/// } ]
/// </code>
/// A place left out has no owner and no fortifications.
/// </summary>
public static partial class ScenarioFile
{
    /// <param name="factions">The ids of every faction in the scenario.</param>
    private static List<ScenarioPlace> Places(IReadOnlyList<PlaceData> data, IReadOnlyList<string> factions, Map map)
    {
        var places = new List<ScenarioPlace>();
        var listedAt = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"places[{i}]";
            var place = data[i];
            string id = PlaceOn(map, place.Place, $"{where}.place");
            if (!listedAt.TryAdd(id, where))
            {
                throw new FormatException($"{where}.place names '{id}', which is already listed at {listedAt[id]}.");
            }

            places.Add(new ScenarioPlace(
                id,
                place.Owner is { } owner ? FactionIn(factions, owner, $"{where}.owner") : null,
                place.Fortifications switch
                {
                    null => 0,
                    >= 0 => place.Fortifications.Value,
                    _ => throw new FormatException($"{where}.fortifications must be 0 or more, but is {place.Fortifications}."),
                }));
        }

        return places;
    }

    private static string FactionIn(IReadOnlyList<string> factions, string faction, string where) =>
        factions.Contains(faction, StringComparer.Ordinal)
            ? faction
            : throw new FormatException($"{where} names '{faction}', which is not one of the scenario's factions.");

    private sealed record PlaceData(string Place, string? Owner = null, int? Fortifications = null);
}
