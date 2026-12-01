namespace LotrTactics.Core.Incidents;

/// <summary>
/// Costs the subject, a company or an army, <paramref name="Days"/> of its next day's travel or march, from 0 to 1. The day
/// after, it travels as before.
/// </summary>
public sealed record Delay(decimal Days) : IncidentEffect;

/// <summary>
/// Gives the company away: every faction of the other side gains a sighting of it where it stands, as detection would
/// give, and knows of the incident. Only a company can be given away.
/// </summary>
public sealed record GiveAway : IncidentEffect;
