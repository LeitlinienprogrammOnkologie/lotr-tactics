using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The goals tied to a place (design §7): to reach, hold, capture or protect it. Armies and characters can strive for
/// each, and a company acts on its members' goals:
/// <code>
/// { "kind": "holdPlace", "place": "place-id", "weight": 1 }      // keep the place: stay there, or go back to it
/// { "kind": "capturePlace", "place": "place-id", "weight": 1 }   // take the place from the other side, then hold it
/// { "kind": "protectPlace", "place": "place-id", "weight": 1 }   // make for the place and stand by it
/// </code>
/// The place must be on the map, and the weight more than 0. A place the striver's own side owns when the run starts
/// can't be captured: an army's side is its faction's, a character's the one they start on. That holds only while those
/// sides can't change against each other: once the scenario can move a disposition, a capture goal on a place another
/// faction then on the striver's side owns loads, since the sides may differ by the time it matters, and while they are the
/// same, the goal counts as holding the place (spec "What a change of side does").
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>
    /// Checks that no capture goal, of a character, an army, an army an anchor adds, or a character or army whose goals an
    /// anchor rewrites, names a place the striver's own side owns when the run starts, unless the owner's side and the striver's
    /// can change against each other (<see cref="SidesCanChange"/>, with <paramref name="movedBy"/> where the scenario
    /// first says something that can move a disposition, or null).
    /// </summary>
    private static void CheckCaptureGoals(
        List<Character> characters, List<Army> armies, List<Anchor> anchors, List<ScenarioPlace> places, List<Faction> factions, string? movedBy)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            Check(characters[i].Goals, $"characters[{i}]", FactionOf(characters[i].Id), StartingSideOf(characters[i]), "character");
        }

        for (int i = 0; i < armies.Count; i++)
        {
            Check(armies[i].Goals, $"armies[{i}]", armies[i].Faction, SideOf(armies[i].Faction), "army");
        }

        for (int i = 0; i < anchors.Count; i++)
        {
            for (int n = 0; n < anchors[i].Effects.Count; n++)
            {
                string where = $"anchors[{i}].effects[{n}]";
                switch (anchors[i].Effects[n])
                {
                    case AddArmy add:
                        Check(add.Army.Goals, $"{where}.army", add.Army.Faction, SideOf(add.Army.Faction), "army");
                        break;
                    case RewriteGoals rewrite:
                        var rewritten = characters.First(c => string.Equals(c.Id, rewrite.Character, StringComparison.Ordinal));
                        Check(rewrite.Goals, where, FactionOf(rewritten.Id), StartingSideOf(rewritten), "character");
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
                if (goals[g] is CapturePlaceGoal capture && side != Side.Neutral
                    && places.Find(p => string.Equals(p.Place, capture.Place, StringComparison.Ordinal))?.Owner is { } owner
                    && SideOf(owner) == side
                    && !SidesCanChange(faction, owner, factions, movedBy))
                {
                    throw new FormatException($"{where}.goals[{g}].place names '{capture.Place}', which the {striver}'s own side owns already.");
                }
            }
        }

        Side SideOf(string faction) => factions.First(f => string.Equals(f.Id, faction, StringComparison.Ordinal)).Side;

        string? FactionOf(string character) => factions.Find(f => f.Members.Contains(character, StringComparer.Ordinal))?.Id;

        Side StartingSideOf(Character character) =>
            factions.Find(f => f.Members.Contains(character.Id, StringComparer.Ordinal)) is { } faction
                ? faction.Side
                : Dispositions.SideOf(character.Disposition);
    }
}
