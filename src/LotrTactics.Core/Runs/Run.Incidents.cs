using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Incidents;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Runs;

/// <summary>Incidents in a run (design §4.1, ADR-0007).</summary>
public sealed partial class Run
{
    private readonly IncidentDraws _incidents;

    /// <summary>Every incident that has happened so far, in the order it happened: which, on which tick, and to whom.</summary>
    public IReadOnlyList<IncidentMet> Incidents => _incidents.Met;

    /// <summary>
    /// Lets every company with a member who acts meet an incident, in the order they stand (<see cref="IncidentDraws"/>),
    /// then every army. A company marching with an army meets none of its own: its army meets them. A company or army can
    /// meet the incidents of the place it came to that day, by <paramref name="movements"/> or <paramref name="marches"/>.
    /// Each incident applies its effects to the company or army at once, and its entry, written by its own template, is
    /// known to the company's factions or the army's.
    /// </summary>
    /// <param name="movements">What the companies did this tick.</param>
    /// <param name="marches">What the armies did this tick.</param>
    private void MeetIncidents(List<Movement> movements, List<ArmyMovement> marches)
    {
        if (!_incidents.Any)
        {
            return;
        }

        // The last place each company or army came to today: ids are unique among both.
        var cameTo = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var arrival in movements.OfType<Arrival>())
        {
            cameTo[arrival.Company.Id] = arrival.Place;
        }

        foreach (var arrival in marches.OfType<ArmyArrival>())
        {
            cameTo[arrival.Army.Id] = arrival.Place;
        }

        foreach (string id in _companies.Select(c => c.Id).ToList())
        {
            int index = _companies.IndexWithId(id);
            if (index >= 0 && _companies[index] is var company && company.Members.Any(_states.Acts) && !_led.HasMarching(index))
            {
                var subject = new IncidentSubject(company.Id, company.Name, company.Position, _states.FactionsOf(company))
                {
                    Sides = [.. company.Members.Where(_states.Acts).Select(_states.SideOf).Distinct()],
                    CameTo = cameTo.GetValueOrDefault(company.Id),
                };
                Meet(subject, company);
            }
        }

        foreach (var army in _armies.ToList())
        {
            var subject = new IncidentSubject(army.Id, army.Name, army.Position, [army.Faction])
            {
                Kind = SubjectKind.Army,
                Sides = [_dispositions.SideOf(army)],
                CameTo = cameTo.GetValueOrDefault(army.Id),
            };
            Meet(subject, company: null);
        }
    }

    /// <summary>Lets <paramref name="subject"/>, the company <paramref name="company"/> or an army, meet an incident if it draws one.</summary>
    private void Meet(IncidentSubject subject, Company? company)
    {
        if (_incidents.Draw(subject, _random, Tick) is not { } incident)
        {
            return;
        }

        var meeting = new IncidentMeeting(subject, company, [.. subject.Factions]);
        foreach (var effect in incident.Effects)
        {
            Apply(effect, meeting);
        }

        // A place incident happened at its place, which the subject may have passed through; a common one where it stands.
        List<(string Slot, string Value)> values =
        [
            (ChronicleSlots.Subject, subject.Name),
            .. incident.Place is { } place ? [(ChronicleSlots.Place, Scenario.Map.Place(place).Name)] : WhereSlots(subject.Position),
        ];
        if (meeting.Member is { } member)
        {
            values.Add((ChronicleSlots.Character, member.Name));
        }

        Write(incident.Template, Scenario.InFactionOrder(meeting.KnownTo), [.. values]);
    }

    /// <summary>Applies <paramref name="effect"/> of the incident being met in <paramref name="meeting"/>.</summary>
    private void Apply(IncidentEffect effect, IncidentMeeting meeting)
    {
        switch (effect)
        {
            case AdjustCompanyPool adjust when meeting.Company is { } company:
                foreach (var character in Whom(adjust.Who, company, meeting))
                {
                    _pools.Nudge(character.Id, adjust.Pool, adjust.By, AdjustCompanyPool.Floor);
                }

                break;
            case AdjustArmyBy adjust when meeting.Subject.Kind == SubjectKind.Army:
                int army = _armies.IndexWithId(meeting.Subject.Id);
                _armies[army] = adjust.Applied(_armies[army], Scenario.Battles.BreakThreshold);
                break;
            case Delay delay:
                DelayNextDay(meeting.Subject, delay.Days);
                break;
            case GiveAway when meeting.Company is { } company:
                meeting.KnownTo.AddRange(GiveAwayToHostileSides(meeting.Subject, company));
                break;
            case Learn learn:
                LearnOfTheNearestFoe(meeting.Subject, learn.Reach);
                break;
            case { ActsOnlyOn: { } kind } when kind != meeting.Subject.Kind:
                // An effect with no one to act on is silent: an incident is colour, not canon.
                break;
            default:
                throw new NotSupportedException($"An incident cannot apply a {effect.GetType().Name} yet.");
        }
    }

    /// <summary>The members who act that an effect acts on: all of them, or the one drawn for the incident.</summary>
    private IEnumerable<Character> Whom(IncidentMembers who, Company company, IncidentMeeting meeting)
    {
        var acting = ActingMembers.Of(company, Scenario, _states.Acts).ToList();
        if (who == IncidentMembers.All)
        {
            return acting;
        }

        meeting.Member ??= _incidents.PickMember(acting, meeting.Subject, _random, Tick);
        return [meeting.Member];
    }

    /// <summary>The slots that say where a subject at <paramref name="position"/> stands: its place, or the places its route runs from and to.</summary>
    private List<(string Slot, string Value)> WhereSlots(Position position) =>
        position switch
        {
            AtPlace at => [(ChronicleSlots.Place, Scenario.Map.Place(at.Place).Name)],
            OnRoute on => [(ChronicleSlots.From, Scenario.Map.Place(on.From).Name), (ChronicleSlots.To, Scenario.Map.Place(on.To).Name)],
            _ => throw new NotSupportedException($"An incident at a {position.GetType().Name} has no chronicle entry yet."),
        };

    /// <summary>
    /// An incident being met: by whom, the company it is (null for an army), the factions that will know its entry, and
    /// the member drawn for its effects that act on one, once one is.
    /// </summary>
    private sealed record IncidentMeeting(IncidentSubject Subject, Company? Company, List<string> KnownTo)
    {
        public Character? Member { get; set; }
    }
}
