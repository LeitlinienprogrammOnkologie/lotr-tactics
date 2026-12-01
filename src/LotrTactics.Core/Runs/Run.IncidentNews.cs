using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Incidents;

namespace LotrTactics.Core.Runs;

/// <summary>The incident effects that cost a subject part of a day or bring news of where others are (design §4.1).</summary>
public sealed partial class Run
{
    /// <summary>
    /// The part of the next day's travel or march each company or army has lost to an incident, by id. Only looked up,
    /// never walked, so its order decides nothing.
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
    /// Gives <paramref name="company"/> away: every faction on the other side from one of its own gains a sighting of it
    /// where it stands, as detection would give. The sighting's searcher is the company itself.
    /// </summary>
    /// <returns>The factions that gained the sighting, in the scenario's faction order.</returns>
    private List<string> GiveAwayToTheOtherSide(Company company)
    {
        var own = Detection.FactionsOf(company, Scenario, _states);
        var sides = own.Select(f => Scenario.Faction(f).Side).ToList();
        var told = Scenario.Factions
            .Where(f => !own.Contains(f.Id, StringComparer.Ordinal) && sides.Exists(side => side.Opposes(f.Side)))
            .Select(f => f.Id)
            .ToList();
        foreach (string faction in told)
        {
            var sighting = new Sighting(faction, company.Id, company.Id, company.Members, company.Position, Tick, Date);
            _beliefs.Teach(faction, beliefs => beliefs.Learn(sighting));
        }

        return told;
    }
}
