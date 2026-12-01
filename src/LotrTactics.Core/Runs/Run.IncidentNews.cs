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
}
