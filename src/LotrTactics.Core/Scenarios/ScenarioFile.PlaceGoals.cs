using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The goals tied to a place (design §7): to reach, hold, capture or protect it. Armies and characters can strive for
/// each, and a company acts on its members' goals:
/// <code>
/// { "kind": "holdPlace", "place": "place-id", "weight": 1 }      // keep the place: stay there, or go back to it
/// { "kind": "capturePlace", "place": "place-id", "weight": 1 }   // take the place from a hostile side, then hold it
/// { "kind": "protectPlace", "place": "place-id", "weight": 1 }   // make for the place and stand by it
/// </code>
/// The place must be on the map, and the weight more than 0. A place the striver's own side owns when the run starts
/// can't be captured: an army's side is its faction's, a character's the one they start on. That holds only while those
/// sides can't change against each other: once the scenario can move a disposition, a capture goal on a place another
/// faction then on the striver's side owns loads, since the sides may differ by the time it matters, and while they are the
/// same, the goal counts as holding the place (spec "What a change of side does"). An edge place can be reached, held and
/// protected, but never captured (design §5).
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>The place a capture goal names, which must be on the map and not an edge place, since no army can capture one.</summary>
    private static string CapturablePlaceOn(Map map, string place, string where) =>
        !map.Place(PlaceOn(map, place, where)).Edge
            ? place
            : throw new FormatException($"{where} names '{place}', an edge place, which no army can capture.");

    /// <summary>
    /// Checks that no capture goal, of a character, an army, an army an anchor adds, or a character or army whose goals an
    /// anchor rewrites, names a place the striver's own side owns when the run starts, unless the owner's side and the striver's
    /// can change against each other (<see cref="SidesCanChange"/>, with <paramref name="movedBy"/> where the scenario
    /// first says something that can move a disposition, or null).
    /// </summary>
    private static void CheckCaptureGoals(
        ScenarioList<Character> characters, ScenarioList<Army> armies, ScenarioList<Anchor> anchors, List<ScenarioPlace> places, List<Faction> factions, Sides sides, string? movedBy)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            Check(characters[i].Goals, characters.WhereIs(i), FactionOf(characters[i].Id), StartingSideOf(characters[i], factions, sides), "character");
        }

        for (int i = 0; i < armies.Count; i++)
        {
            Check(armies[i].Goals, armies.WhereIs(i), armies[i].Faction, SideOf(armies[i].Faction), "army");
        }

        for (int i = 0; i < anchors.Count; i++)
        {
            for (int n = 0; n < anchors[i].Effects.Count; n++)
            {
                string where = $"{anchors.WhereIs(i)}.effects[{n}]";
                switch (anchors[i].Effects[n])
                {
                    case AddArmy add:
                        Check(add.Army.Goals, $"{where}.army", add.Army.Faction, SideOf(add.Army.Faction), "army");
                        break;
                    case RewriteGoals rewrite:
                        var rewritten = characters.First(c => string.Equals(c.Id, rewrite.Character, StringComparison.Ordinal));
                        Check(rewrite.Goals, where, FactionOf(rewritten.Id), StartingSideOf(rewritten, factions, sides), "character");
                        break;
                    case RewriteArmyGoals rewrite:
                        string faction = Scenario.Fielded(armies, anchors).First(a => string.Equals(a.Id, rewrite.Army, StringComparison.Ordinal)).Faction;
                        Check(rewrite.Goals, where, faction, SideOf(faction), "army");
                        break;
                }
            }
        }

        void Check(IReadOnlyList<Goal> goals, string where, string? faction, Side side, string striver)
        {
            for (int g = 0; g < goals.Count; g++)
            {
                if (goals[g] is CapturePlaceGoal capture && !side.IsNeutral
                    && places.Find(p => string.Equals(p.Place, capture.Place, StringComparison.Ordinal))?.Owner is { } owner
                    && SideOf(owner) == side
                    && !SidesCanChange(faction, owner, factions, movedBy))
                {
                    throw new FormatException($"{where}.goals[{g}].place names '{capture.Place}', which the {striver}'s own side owns already.");
                }
            }
        }

        Side SideOf(string faction) => StartingSideOf(faction, factions, sides);

        string? FactionOf(string character) => factions.Find(f => f.Members.Contains(character, StringComparer.Ordinal))?.Id;
    }
}
