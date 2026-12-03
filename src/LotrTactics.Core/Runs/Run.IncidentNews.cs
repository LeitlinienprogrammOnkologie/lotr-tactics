using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>The incident effects that cost a subject part of a day or bring news of where others are (design §4.1).</summary>
public sealed partial class Run
{
    /// <summary>
    /// The part of the next day's travel or march each company or army has lost to an incident, by id. Only looked up,
    /// never walked, so its order decides nothing; the snapshot lists it in the ordinal order of the ids.
    /// </summary>
    private readonly Dictionary<string, decimal> _delays = new(StringComparer.Ordinal);

    /// <summary>
    /// Costs the company or army <paramref name="subject"/> <paramref name="days"/> of its next day's travel or march. Delays
    /// on the same day add up, to at most the whole day.
    /// </summary>
    private void DelayNextDay(IncidentSubject subject, decimal days) =>
        _delays[subject.Id] = Math.Min(Travel.DaysPerTick, DelayOf(subject.Id) + days);

    /// <summary>The part of today's travel or march the company or army <paramref name="id"/> lost to an incident yesterday.</summary>
    private decimal DelayOf(string id) => _delays.GetValueOrDefault(id);

    /// <summary>
    /// Gives <paramref name="company"/>, the incident's <paramref name="subject"/>, away: every faction other than its own
    /// on a side hostile to one of the sides it is on gains a sighting of it where it stands, as detection would give.
    /// The sighting's searcher is the company itself.
    /// </summary>
    /// <returns>The factions that gained the sighting, in the scenario's faction order.</returns>
    private List<string> GiveAwayToHostileSides(IncidentSubject subject, Company company)
    {
        var told = Scenario.Factions
            .Where(f => !subject.Factions.Contains(f.Id, StringComparer.Ordinal) && IsHostileTo(subject.Sides, _dispositions.SideOf(f.Id)))
            .Select(f => f.Id)
            .ToList();
        foreach (string faction in told)
        {
            var sighting = new Sighting(faction, company.Id, company.Id, company.Members, company.Position, Tick, Date);
            _beliefs.Teach(faction, beliefs => beliefs.Learn(sighting));
        }

        return told;
    }

    /// <summary>
    /// Tells the factions of <paramref name="subject"/> where the nearest company or army of a side hostile to it within
    /// <paramref name="reach"/> travel days truly is: each gains a sighting of it, as detection would give, with the
    /// subject as the searcher. Companies with a member who acts come first, in the order they stand, then armies, and of
    /// two as near, the first is found. With no one in reach, nothing is learned.
    /// </summary>
    private void LearnOfTheNearestFoe(IncidentSubject subject, decimal reach)
    {
        var companies = _companies
            .Where(c => !string.Equals(c.Id, subject.Id, StringComparison.Ordinal) && c.Members.Any(_states.Acts))
            .Where(c => Detection.FactionsOf(c, Scenario, _states).Exists(f => IsHostileTo(subject.Sides, _dispositions.SideOf(f))))
            .Select(c => (Company: (Company?)c, Army: (Army?)null, c.Position));
        var armies = _armies
            .Where(a => !string.Equals(a.Id, subject.Id, StringComparison.Ordinal) && IsHostileTo(subject.Sides, _dispositions.SideOf(a)))
            .Select(a => (Company: (Company?)null, Army: (Army?)a, Position: a.PositionInTravelDays()));

        (Company? Company, Army? Army) nearest = (null, null);
        decimal? nearestDays = null;
        foreach (var (company, army, position) in companies.Concat(armies))
        {
            if (Scenario.Map.TravelDaysBetween(subject.Position, position, _work) is { } days && days <= reach && (nearestDays is null || days < nearestDays))
            {
                (nearest, nearestDays) = ((company, army), days);
            }
        }

        foreach (string faction in subject.Factions)
        {
            if (nearest.Company is { } company)
            {
                var sighting = new Sighting(faction, subject.Id, company.Id, company.Members, company.Position, Tick, Date);
                _beliefs.Teach(faction, beliefs => beliefs.Learn(sighting));
            }
            else if (nearest.Army is { } army)
            {
                var sighting = new ArmySighting(faction, subject.Id, army.Id, army.Faction, army.Strength, army.Position, Tick, Date);
                _beliefs.Teach(faction, beliefs => beliefs.Learn(sighting));
            }
        }
    }

    /// <summary>Whether <paramref name="side"/> is hostile to one of <paramref name="sides"/>.</summary>
    private bool IsHostileTo(IReadOnlyList<Side> sides, Side side) => sides.Any(s => _dispositions.AreHostile(s, side));
}
