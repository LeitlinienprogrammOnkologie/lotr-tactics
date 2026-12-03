using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The companies at rest in a run: those with no turn to take (<see cref="Run.SimulateTick"/>), since it would change nothing,
/// and won't until something disturbs them. A company comes to rest at a place where
/// <list type="bullet">
/// <item>every goal of its members who act leads there, whatever anyone believes (<see cref="PlaceGoal"/>), or they have none,</item>
/// <item>no anchor that has yet to roll needs a member of it,</item>
/// <item>and no member of it leads an army.</item>
/// </list>
/// It is disturbed once it is no longer as it was, with the same members at the same place, once a member's state or goals
/// change, or an item's lure pulls them, and when an army takes a new leader.
/// </summary>
internal sealed class RestingCompanies(CompanyList companies, ArmyList armies, CharacterStates states, CharacterGoals goals, AnchorEngine anchors)
{
    /// <summary>By its index, each company as it was when it came to rest, or null.</summary>
    private readonly List<Company?> _resting = [];
    private int _statesAsOf;
    private int _goalsAsOf;
    private int _leadersAsOf;

    /// <summary>Whether <paramref name="company"/>, the one with the index <paramref name="index"/>, is at rest.</summary>
    public bool Has(Company company, int index)
    {
        for (; _statesAsOf < states.Changes.Count; _statesAsOf++)
        {
            Disturb(states.Changes[_statesAsOf].Character);
        }

        for (; _goalsAsOf < goals.Rewritten.Count; _goalsAsOf++)
        {
            Disturb(goals.Rewritten[_goalsAsOf]);
        }

        if (_leadersAsOf != armies.LeadersTaken)
        {
            _resting.Clear();
            _leadersAsOf = armies.LeadersTaken;
        }

        return index < _resting.Count && ReferenceEquals(_resting[index], company);
    }

    /// <summary>Notes that <paramref name="company"/>, the one with the index <paramref name="index"/>, is at rest if it is, having taken its turn.</summary>
    public void Note(Company company, int index)
    {
        if (!IsAtRest(company))
        {
            return;
        }

        while (_resting.Count <= index)
        {
            _resting.Add(null);
        }

        _resting[index] = company;
    }

    /// <summary>Has the company of <paramref name="character"/> take its turn again.</summary>
    public void Disturb(string character)
    {
        if (companies.IndexOfCompanyOf(character) is var index and >= 0 && index < _resting.Count)
        {
            _resting[index] = null;
        }
    }

    private bool IsAtRest(Company company)
    {
        if (company.Position is not AtPlace at || armies.HasLeaderFrom(company) || anchors.MayNeedOneOf(company))
        {
            return false;
        }

        for (int m = 0; m < company.Members.Count; m++)
        {
            if (!states.Acts(company.Members[m]))
            {
                continue;
            }

            var wanted = goals.Of(company.Members[m]);
            for (int i = 0; i < wanted.Count; i++)
            {
                if (wanted[i] is not PlaceGoal goal || !string.Equals(goal.Place, at.Place, StringComparison.Ordinal))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
