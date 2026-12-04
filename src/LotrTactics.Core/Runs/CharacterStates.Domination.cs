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

    /// <summary>Whether a member of <paramref name="company"/> is dominated now.</summary>
    public bool IsAnyDominatedIn(Company company)
    {
        for (int i = 0; _dominators.Count > 0 && i < company.Members.Count; i++)
        {
            if (_dominators.ContainsKey(company.Members[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Leaves the dominated members of the company with the id <paramref name="company"/>, which is about to move on from
    /// where it stands, behind there, each as a company of one named after them (<see cref="CompanyChanges.Leave"/>), in
    /// the order the company lists them, since a dominated character stays where they are.
    /// </summary>
    public void LeaveDominatedBehind(CompanyList companies, string company)
    {
        foreach (string member in companies.WithId(company)!.Members.Where(_dominators.ContainsKey).ToList())
        {
            CompanyChanges.Leave(companies, member, _scenario.Character(member).Name);
        }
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
                NoteSubdued(character.Id, CharacterState.Subdued);
            }
        }
    }

    /// <summary>Ends <paramref name="character"/>'s domination, if they are dominated, as any change of their state does.</summary>
    /// <returns>Whether they were dominated.</returns>
    private bool EndDomination(string character) => _dominators.Remove(character);
}
