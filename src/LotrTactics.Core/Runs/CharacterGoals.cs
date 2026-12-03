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
    private readonly Scenario _scenario;
    private readonly Dictionary<string, IReadOnlyList<Goal>> _goals = new(StringComparer.Ordinal);

    /// <summary>Those with a goal to sway a faction, by their indexes in the scenario's order of characters.</summary>
    private readonly SortedSet<int> _envoys = [];
    private List<string>? _envoyIds;
    private readonly List<string> _rewritten = [];

    public CharacterGoals(Scenario scenario)
    {
        _scenario = scenario;
        foreach (var character in scenario.Characters)
        {
            _goals.Add(character.Id, character.Goals);
            NoteEnvoy(character.Id, character.Goals);
        }
    }

    /// <summary>The characters with a goal to sway a faction (<see cref="SwayFactionGoal"/>), in the scenario's order.</summary>
    public IReadOnlyList<string> Envoys => _envoyIds ??= [.. _envoys.Select(i => _scenario.Characters[i].Id)];

    /// <summary>The characters whose goals have been rewritten so far, each as often as they were, in the order it happened.</summary>
    public IReadOnlyList<string> Rewritten => _rewritten;

    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public IReadOnlyList<Goal> Of(string character) =>
        _goals.TryGetValue(character, out var goals) ? goals : throw new KeyNotFoundException($"The scenario has no character '{character}'.");

    /// <summary><paramref name="character"/>'s goals become <paramref name="goals"/>, in place of all they had.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public void Rewrite(string character, IReadOnlyList<Goal> goals)
    {
        _ = Of(character);
        _goals[character] = goals;
        _rewritten.Add(character);
        NoteEnvoy(character, goals);
    }

    private void NoteEnvoy(string character, IReadOnlyList<Goal> goals)
    {
        _envoyIds = null;
        int index = _scenario.IndexOfCharacter(character);
        if (goals.Any(g => g is SwayFactionGoal))
        {
            _envoys.Add(index);
        }
        else
        {
            _envoys.Remove(index);
        }
    }
}
