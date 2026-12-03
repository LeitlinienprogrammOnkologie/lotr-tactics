using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>
/// What a faction changing side, or two sides becoming hostile, does to who travels with whom (spec "When it takes
/// effect"). Everything else that depends on side or on hostility reads it as it is now (<see cref="FactionDispositions"/>),
/// so a change takes effect there with no step of its own.
/// </summary>
public sealed partial class Run
{
    /// <summary>
    /// Parts the companions that the day's changes of side and of hostility have put on hostile sides. Each active member
    /// of a faction that changed side today who now travels with someone acting for a side hostile to theirs leaves
    /// alone, as a corrupted character does, from where their company stands (<see cref="CompanyChanges.Leave"/>). So does
    /// each member who acts, for the side they switched to if they are corrupted, who travels with someone acting for a
    /// side that became hostile to theirs today and who comes before them in the company: the company keeps those who come
    /// first in it. Neutrals may travel with any side, and a corrupted member stays on the side they switched to whatever
    /// their faction does, so neither leaves for a change of side. Companies go in the order they stand, and their members
    /// in theirs, so of companions whose factions both changed side today, the first
    /// leaves.
    /// </summary>
    private void PartHostileCompanions()
    {
        var changed = _dispositions.Changes.Where(c => c.Tick == Tick).Select(c => c.Faction).ToHashSet(StringComparer.Ordinal);
        var madeHostile = _dispositions.HostilityChanges
            .Where(c => c.Tick == Tick && _dispositions.AreHostile(c.First, c.Second))
            .Select(c => new HostilePair(c.First, c.Second))
            .ToList();
        if (changed.Count == 0 && madeHostile.Count == 0)
        {
            return;
        }

        foreach (string member in _companies.SelectMany(c => c.Members).ToList())
        {
            if (!_states.Acts(member))
            {
                continue;
            }

            bool changedSide = _states.Of(member) == CharacterState.Active && Scenario.FactionOf(member) is { } faction && changed.Contains(faction);
            var side = _states.SideOf(member);
            var company = _companies.CompanyOf(member)!;
            int place = company.Members.ToList().IndexOf(member);
            if (company.Members.Where((other, at) => at != place && _states.Acts(other) && PartsFrom(other, at)).Any())
            {
                CompanyChanges.Leave(_companies, member, Scenario.Character(member).Name);
            }

            bool PartsFrom(string other, int at)
            {
                var otherSide = _states.SideOf(other);
                return _states.AreHostile(otherSide, side)
                    && (changedSide || (at < place && madeHostile.Exists(p => p.Between(side, otherSide))));
            }
        }
    }
}
