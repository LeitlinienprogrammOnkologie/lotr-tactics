using LotrTactics.Core.Decisions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The goals every character in a run strives for (design §7), and <see cref="Rewrite"/>, the one way they change. Every
/// character starts with the goals the scenario gives them. Whatever rewrites them (an anchor, design §4) goes through
/// <see cref="Rewrite"/>, and decisions read them through <see cref="Of"/>.
/// </summary>
internal sealed class CharacterGoals
{
    private readonly Dictionary<string, IReadOnlyList<Goal>> _goals = new(StringComparer.Ordinal);

    public CharacterGoals(Scenario scenario)
    {
        foreach (var character in scenario.Characters)
        {
            _goals.Add(character.Id, character.Goals);
        }
    }

    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public IReadOnlyList<Goal> Of(string character) =>
        _goals.TryGetValue(character, out var goals) ? goals : throw new KeyNotFoundException($"The scenario has no character '{character}'.");

    /// <summary><paramref name="character"/>'s goals become <paramref name="goals"/>, in place of all they had.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public void Rewrite(string character, IReadOnlyList<Goal> goals)
    {
        _ = Of(character);
        _goals[character] = goals;
    }
}
