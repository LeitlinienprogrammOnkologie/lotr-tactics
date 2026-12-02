using LotrTactics.Core.Factions;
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

/// <summary>
/// Only a subject that came to <paramref name="Place"/> that day, stopping there or passing through, can meet the
/// incident: what makes a place incident its place's. A subject that stayed at the place all day did not come to it.
/// </summary>
public sealed record ComesTo(string Place) : IncidentFilter
{
    internal override bool Admits(IncidentSubject subject, Map map) => string.Equals(subject.CameTo, Place, StringComparison.Ordinal);
}

/// <summary>Only a subject standing at a place, any place, can meet the incident: a common incident's <c>"where": "place"</c>.</summary>
public sealed record AtAPlace : IncidentFilter
{
    internal override bool Admits(IncidentSubject subject, Map map) => subject.Position is AtPlace;
}

/// <summary>Only a subject on a route, any route, can meet the incident: a common incident's <c>"where": "route"</c>.</summary>
public sealed record OnARoute : IncidentFilter
{
    internal override bool Admits(IncidentSubject subject, Map map) => subject.Position is OnRoute;
}

/// <summary>
/// A subject on a route can meet the incident only if the route's terrain is one of <paramref name="Terrains"/>, names from
/// the map's own vocabulary. It does not keep the incident from a subject at a place.
/// </summary>
public sealed record OnTerrain(IReadOnlyList<string> Terrains) : IncidentFilter
{
    internal override bool Admits(IncidentSubject subject, Map map) =>
        subject.Position is not OnRoute on || Terrains.Contains(map.Route(on.Route).Terrain, StringComparer.Ordinal);
}

/// <summary>
/// Only a subject on <paramref name="Side"/> can meet the incident. A company is on the side of each of its members who
/// act, so one with a member on that side can meet it.
/// </summary>
public sealed record OnSide(Side Side) : IncidentFilter
{
    internal override bool Admits(IncidentSubject subject, Map map) => subject.Sides.Contains(Side);
}

/// <summary>What kind of subject meets an incident.</summary>
public enum SubjectKind
{
    /// <summary>A company with a member who acts.</summary>
    Company,

    /// <summary>An army.</summary>
    Army,
}

/// <summary>Only a subject of <paramref name="Kind"/> can meet the incident: the incidents file's <c>subject</c>.</summary>
public sealed record MetBy(SubjectKind Kind) : IncidentFilter
{
    internal override bool Admits(IncidentSubject subject, Map map) => subject.Kind == Kind;
}
