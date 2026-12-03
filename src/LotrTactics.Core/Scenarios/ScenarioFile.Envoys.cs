using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Envoys (design §8, spec "Envoys"). A character's goal, or one an anchor gives them, can be to sway a faction: to make
/// for its leader and argue there for the character's side.
/// <code>
/// { "kind": "swayFaction", "faction": "faction-id", "weight": 1 }   // the faction must be one of the scenario's, and not fixed
/// </code>
/// A faction may say how hard it is to sway:
/// <code>
/// "factions": [ { ...,
///   "resistance": 5 } ]   // optional, from 1 to 10 like a rating, 5 if left out: what an envoy argues against with no rival there
/// </code>
/// How far a won contest moves the faction is the scenario's <c>"sway"</c> section's <c>"envoyShift"</c> (see
/// ScenarioFile.Sway.cs).
/// </summary>
public static partial class ScenarioFile
{
    /// <summary><paramref name="factions"/> with the resistances <paramref name="data"/> gives them.</summary>
    private static ScenarioList<Faction> WithResistances(ScenarioList<Faction> factions, IReadOnlyList<FactionData> data) =>
        factions.As(factions.Select((faction, i) => data[i].Resistance switch
        {
            null => faction,
            >= Ratings.Lowest and <= Ratings.Highest => faction with { Resistance = data[i].Resistance!.Value },
            var resistance => throw new FormatException($"{factions.WhereIs(i)}.resistance must be from {Ratings.Lowest} to {Ratings.Highest}, but is {resistance}."),
        }));

    /// <summary>
    /// Checks that every goal to sway a faction, a character's or one an anchor gives them, names one of the scenario's
    /// factions, and not a fixed one, which no envoy can sway.
    /// </summary>
    private static void CheckSwayGoals(ScenarioList<Character> characters, ScenarioList<Anchor> anchors, List<Faction> factions)
    {
        foreach (var (goal, where) in SwayGoalsOf(characters, anchors))
        {
            var faction = factions.Find(f => string.Equals(f.Id, goal.Faction, StringComparison.Ordinal))
                ?? throw new FormatException($"{where}.faction names '{goal.Faction}', which is not one of the scenario's factions.");
            if (faction.Fixed)
            {
                throw new FormatException($"{where}.faction names '{goal.Faction}', whose disposition is fixed, so no envoy can sway it.");
            }
        }
    }

    /// <summary>
    /// Every goal to sway a faction in the scenario, with where it is written, such as "characters[3].goals[0]": the
    /// characters' own, in order, then those the anchors' effects give, in order.
    /// </summary>
    private static IEnumerable<(SwayFactionGoal Goal, string Where)> SwayGoalsOf(ScenarioList<Character> characters, ScenarioList<Anchor> anchors) =>
        characters
            .SelectMany((character, i) => GoalsIn(character.Goals, characters.WhereIs(i)))
            .Concat(EffectsOf(anchors).SelectMany(e => e.Effect is RewriteGoals rewrite ? GoalsIn(rewrite.Goals, e.Where) : []));

    private static IEnumerable<(SwayFactionGoal Goal, string Where)> GoalsIn(IReadOnlyList<Goal> goals, string where) =>
        goals.Select((goal, g) => (Goal: goal as SwayFactionGoal, Where: $"{where}.goals[{g}]"))
            .Where(g => g.Goal is not null)
            .Select(g => (g.Goal!, g.Where));

    private sealed record SwayFactionGoalData(string Faction, double Weight) : GoalData(Weight);
}
