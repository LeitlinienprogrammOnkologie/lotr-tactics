using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>
/// What a faction changing side does to who travels with whom (spec "What a change of side does"). Everything else that
/// depends on side reads it as it is now (<see cref="FactionDispositions"/>), so a change of side takes effect there with
/// no step of its own.
/// </summary>
public sealed partial class Run
{
    /// <summary>
    /// Parts the companions that the day's changes of side have put on opposite sides, the good side and the evil side:
    /// each active member of a faction that changed side today who now travels with someone acting for the side opposed
    /// to theirs leaves alone, as a corrupted character does, from where their company stands
    /// (<see cref="CompanyChanges.Leave"/>). Neutrals may travel with either side, and a corrupted member stays on the
    /// side they switched to, so neither leaves for a change of side. Companies go in the order they stand, and their
    /// members in theirs, so of companions whose factions both changed side today, the first leaves.
    /// </summary>
    private void PartOpposedCompanions()
    {
        var changed = _dispositions.Changes.Where(c => c.Tick == Tick).Select(c => c.Faction).ToHashSet(StringComparer.Ordinal);
        if (changed.Count == 0)
        {
            return;
        }

        foreach (string member in _companies.SelectMany(c => c.Members).ToList())
        {
            if (_states.Of(member) != CharacterState.Active || Scenario.FactionOf(member) is not { } faction || !changed.Contains(faction))
            {
                continue;
            }

            var side = _states.SideOf(member);
            var company = _companies.CompanyOf(member)!;
            if (company.Members.Any(other => !string.Equals(other, member, StringComparison.Ordinal) && _states.Acts(other) && _states.SideOf(other).Opposes(side)))
            {
                CompanyChanges.Leave(_companies, member, Scenario.Character(member).Name);
            }
        }
    }
}
