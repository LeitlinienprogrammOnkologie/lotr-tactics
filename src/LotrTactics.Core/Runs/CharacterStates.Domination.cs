using LotrTactics.Core.Characters;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Who dominates whom (design §5, spec "Domination"). A dominated character is subdued, held by a named character, their
/// dominator, at the same place. They start the run so, as the scenario says (<see cref="Character.DominatedBy"/>), and
/// stay so until their state changes in any way (<see cref="Change"/>): going free, or being killed.
/// </summary>
internal sealed partial class CharacterStates
{
    private readonly Dictionary<string, string> _dominators = new(StringComparer.Ordinal);

    /// <summary>The id of the character who dominates <paramref name="character"/> now, or null if no one does.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public string? DominatorOf(string character)
    {
        _ = StandingOf(character);
        return _dominators.GetValueOrDefault(character);
    }

    /// <summary>Puts each character the scenario starts dominated in the subdued state, held by their dominator.</summary>
    private void StartDominated()
    {
        foreach (var character in _scenario.Characters)
        {
            if (character.DominatedBy is { } dominator)
            {
                _standings[character.Id] = _standings[character.Id] with { State = CharacterState.Subdued };
                _dominators.Add(character.Id, dominator);
            }
        }
    }

    /// <summary>Ends <paramref name="character"/>'s domination, if they are dominated, as any change of their state does.</summary>
    /// <returns>Whether they were dominated.</returns>
    private bool EndDomination(string character) => _dominators.Remove(character);
}
