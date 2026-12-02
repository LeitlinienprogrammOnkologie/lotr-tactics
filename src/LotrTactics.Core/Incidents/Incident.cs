using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Incidents;

/// <summary>
/// A small, non-canonical event drawn at random for a company or an army where it stands or travels (design §4.1,
/// ADR-0007). It only nudges a
/// run: its effects come from a light set that never kills, captures, moves a character, changes a goal or disposition,
/// or touches an item, and it names no character (ADR-0005). Fate cannot act on it.
/// </summary>
/// <param name="Place">
/// The place a place incident belongs to, which a subject meets on a day it comes to that place and which can happen at
/// most once per run, or null for a common incident, which can happen anywhere its filters allow and to each subject at
/// most once per run.
/// </param>
/// <param name="Weight">How likely it is to be the one drawn, against the others that fit: more than 0.</param>
/// <param name="Filters">Who can meet it, and where: all of them must admit the subject.</param>
/// <param name="Effects">What it does to the subject that meets it, in order.</param>
/// <param name="Template">
/// Its chronicle entry, with the slots <c>{date}</c>, <c>{subject}</c>, <c>{place}</c> (for a place incident, its place;
/// for a common incident, the place the subject stands at), <c>{from}</c> and <c>{to}</c> where a common incident's
/// subject is on a route, and <c>{character}</c> where an effect picked one member.
/// </param>
public sealed record Incident(
    string Id,
    string Name,
    string? Place,
    double Weight,
    IReadOnlyList<IncidentFilter> Filters,
    IReadOnlyList<IncidentEffect> Effects,
    ChronicleTemplate Template)
{
    /// <summary>
    /// Whether <paramref name="subject"/> can meet this incident where it stands: every filter admits it, and, for an army,
    /// no effect picks one member, whom the template would name.
    /// </summary>
    internal bool Fits(IncidentSubject subject, Map map) =>
        Filters.All(f => f.Admits(subject, map)) && (subject.Kind == SubjectKind.Company || !Effects.Any(e => e.PicksAMember));
}

/// <summary>
/// The incidents of a scenario and how often they happen (design §4.1, §16). A scenario without an incidents section has
/// none, and plays as it would without incidents.
/// </summary>
/// <param name="DailyChance">The chance, from 0 to 1, that a subject meets an incident on a given day.</param>
/// <param name="Incidents">
/// Every incident: the place incidents in the map's place order, each place's in file order, then the common incidents
/// in file order.
/// </param>
public sealed record IncidentRules(double DailyChance, IReadOnlyList<Incident> Incidents)
{
    /// <summary>
    /// How many days after a common incident happens it cannot happen again, to anyone: 0 or more. On the day it happens,
    /// nobody else meets it either. The subject that met it never meets it again.
    /// </summary>
    public int Cooldown { get; init; }

    /// <summary>No incidents at all.</summary>
    public static IncidentRules None { get; } = new(0, []);
}

/// <summary>An incident that happened: <paramref name="Incident"/> met on <paramref name="Tick"/> by the company or army <paramref name="Subject"/>.</summary>
public sealed record IncidentMet(string Incident, int Tick, string Subject);

/// <summary>
/// Who meets an incident, and where: a company with a member who acts, or an army. Its factions know the incident's entry.
/// </summary>
/// <param name="Factions">The ids of the subject's factions, in the scenario's faction order.</param>
internal sealed record IncidentSubject(string Id, string Name, Position Position, IReadOnlyList<string> Factions)
{
    /// <summary>Whether the subject is a company or an army.</summary>
    public SubjectKind Kind { get; init; } = SubjectKind.Company;

    /// <summary>The sides the subject is on: for a company, those of its members who act.</summary>
    public IReadOnlyList<Side> Sides { get; init; } = [];

    /// <summary>
    /// The id of the place the subject came to that day, stopping there or passing through, the last if it came to
    /// several, or null if it came to none, as when it stayed where it was all day.
    /// </summary>
    public string? CameTo { get; init; }
}
