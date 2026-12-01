namespace LotrTactics.Core.Incidents;

/// <summary>
/// Costs the subject, a company or an army, <paramref name="Days"/> of its next day's travel or march, from 0 to 1. The day
/// after, it travels as before.
/// </summary>
public sealed record Delay(decimal Days) : IncidentEffect;
