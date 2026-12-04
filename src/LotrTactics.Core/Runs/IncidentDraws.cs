using LotrTactics.Core.Incidents;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Draws a run's incidents (design §4.1). Once a day, a subject draws against the scenario's daily chance. On a hit, one
/// of the incidents that fit it is drawn by weight: the incidents of the place it came to that day that have not
/// happened yet in the run, and the common incidents that fit it where it stands, that are not resting and that it has
/// not met before. If none fits, nothing happens. A place incident that happens is spent for the run, whoever met it. A
/// common incident that happens rests for the scenario's cooldown, for everyone, and never comes to the same subject
/// again.
/// </summary>
/// <remarks>
/// Every draw is on the "incidents" stream, keyed by the tick and the subject's id, so incidents never shift another
/// stream's draws (ADR-0004), and a company or army meets the same draws whatever else happens that day. The chance, the
/// pick and the member an effect picks are different draws under that key (<see cref="ChanceDraw"/>,
/// <see cref="PickDraw"/>, <see cref="MemberDraw"/>). Company and army ids are unique among both, so no two subjects share
/// a key.
/// </remarks>
internal sealed class IncidentDraws
{
    private static readonly RandomStream Stream = RandomStream.Named("incidents");

    private const ulong ChanceDraw = 0;
    private const ulong PickDraw = 1;
    private const ulong MemberDraw = 2;

    private readonly Scenario _scenario;
    private readonly HashSet<string> _spent = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _lastMet = new(StringComparer.Ordinal);
    private readonly HashSet<(string Incident, string Subject)> _commonsMet = [];
    private readonly List<IncidentMet> _met = [];

    public IncidentDraws(Scenario scenario) => _scenario = scenario;

    /// <summary>Whether the scenario has any incidents to draw.</summary>
    public bool Any => _scenario.Incidents.Incidents.Count > 0;

    /// <summary>Every incident that has happened so far, in the order it happened.</summary>
    public IReadOnlyList<IncidentMet> Met => _met;

    /// <summary>The ids of the place incidents that have happened, in the scenario's order.</summary>
    public IReadOnlyList<string> Spent => [.. _scenario.Incidents.Incidents.Select(i => i.Id).Where(_spent.Contains)];

    /// <summary>Every common incident that has happened and the tick it last happened on, in the scenario's order.</summary>
    public IReadOnlyList<(string Incident, int Tick)> LastMet =>
        [.. _scenario.Incidents.Incidents.Where(i => _lastMet.ContainsKey(i.Id)).Select(i => (i.Id, _lastMet[i.Id]))];

    /// <summary>Every common incident each subject has met, and so never meets again, in the order they happened.</summary>
    public IReadOnlyList<(string Incident, string Subject)> CommonsMet =>
        [.. _met.Where(m => _commonsMet.Contains((m.Incident, m.Subject))).Select(m => (m.Incident, m.Subject))];

    /// <summary>
    /// Draws whether <paramref name="subject"/> meets an incident on <paramref name="tick"/>, and which. The one it meets
    /// is recorded as having happened, and a place incident is spent.
    /// </summary>
    /// <returns>The incident met, or null if the chance missed or no incident fits.</returns>
    public Incident? Draw(IncidentSubject subject, KeyedRandom random, int tick)
    {
        var rules = _scenario.Incidents;
        if (random.Uniform(Key(random, subject, tick, ChanceDraw)) >= rules.DailyChance)
        {
            return null;
        }

        var fitting = rules.Incidents
            .Where(i => !_spent.Contains(i.Id) && !Resting(i, tick) && !_commonsMet.Contains((i.Id, subject.Id)) && i.Fits(subject, _scenario.Map))
            .ToList();
        if (fitting.Count == 0)
        {
            return null;
        }

        var incident = ByWeight(fitting, random.Uniform(Key(random, subject, tick, PickDraw)));
        if (incident.Place is not null)
        {
            _spent.Add(incident.Id);
        }
        else
        {
            _lastMet[incident.Id] = tick;
            _commonsMet.Add((incident.Id, subject.Id));
        }

        _met.Add(new IncidentMet(incident.Id, tick, subject.Id));
        return incident;
    }

    /// <summary>One of <paramref name="members"/>, drawn for an effect of the incident <paramref name="subject"/> met on <paramref name="tick"/>.</summary>
    public T PickMember<T>(IReadOnlyList<T> members, IncidentSubject subject, KeyedRandom random, int tick) =>
        members[Math.Min(members.Count - 1, (int)(random.Uniform(Key(random, subject, tick, MemberDraw)) * members.Count))];

    /// <summary>Whether the common incident <paramref name="incident"/> happened too recently to happen on <paramref name="tick"/>.</summary>
    private bool Resting(Incident incident, int tick) =>
        _lastMet.TryGetValue(incident.Id, out int last) && tick <= last + _scenario.Incidents.Cooldown;

    /// <summary>The incident <paramref name="draw"/>, from 0 to 1, falls on when each takes a share as large as its weight, in order.</summary>
    private static Incident ByWeight(List<Incident> incidents, double draw)
    {
        double left = draw * incidents.Sum(i => i.Weight);
        foreach (var incident in incidents)
        {
            left -= incident.Weight;
            if (left < 0)
            {
                return incident;
            }
        }

        return incidents[^1];
    }

    private static DrawKey Key(KeyedRandom random, IncidentSubject subject, int tick, ulong index) =>
        new(Stream, random.KeyOf(subject.Id), (ulong)tick, index);
}
