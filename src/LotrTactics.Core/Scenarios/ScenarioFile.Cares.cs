using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The places a faction cares about (design §8, spec "Events"): its land, its forests. Its shape:
/// <code>
/// "factions": [ {
///   ...,
///   "cares": [ "place-id", ... ]   // optional: places on the map, each named once
/// } ]
/// </code>
/// Each day a side the faction isn't on harms one of them, standing, fighting or capturing there, moves the faction away
/// from that side by <c>sway.harmShift</c> (ScenarioFile.Sway.cs). A faction that is not fixed and cares about a place
/// can therefore change side, so the scenario needs the templates for it (ScenarioFile.Dispositions.cs).
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>
    /// <paramref name="factions"/> with the places <paramref name="data"/> says each cares about: places on the map, each
    /// named once.
    /// </summary>
    private static ScenarioList<Faction> WithCares(ScenarioList<Faction> factions, IReadOnlyList<FactionData> data, Map map)
    {
        return factions.As(
            factions.Select((faction, i) => data[i].Cares is { } cares ? faction with { Cares = Places(cares, $"{factions.WhereIs(i)}.cares") } : faction));

        List<string> Places(IReadOnlyList<string> cares, string where)
        {
            var places = new List<string>();
            for (int c = 0; c < cares.Count; c++)
            {
                string place = PlaceOn(map, cares[c], $"{where}[{c}]");
                if (places.Contains(place, StringComparer.Ordinal))
                {
                    throw new FormatException($"{where}[{c}] names '{place}', which the faction cares about already.");
                }

                places.Add(place);
            }

            return places;
        }
    }
}
