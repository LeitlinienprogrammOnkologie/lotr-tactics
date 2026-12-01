using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Incidents;

/// <summary>
/// Who can meet an incident, and where (design §4.1). An incident fits a subject only if every one of its filters admits
/// it.
/// </summary>
public abstract record IncidentFilter
{
    /// <summary>Whether <paramref name="subject"/> can meet the incident where it stands on <paramref name="map"/>.</summary>
    internal abstract bool Admits(IncidentSubject subject, Map map);
}

/// <summary>Only a subject standing at <paramref name="Place"/> can meet the incident: what makes a place incident its place's.</summary>
public sealed record StandsAt(string Place) : IncidentFilter
{
    internal override bool Admits(IncidentSubject subject, Map map) =>
        subject.Position is AtPlace at && string.Equals(at.Place, Place, StringComparison.Ordinal);
}
