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
    /// Lets every company with a member who acts meet an incident, in the order they stand (<see cref="IncidentDraws"/>).
    /// A company marching with an army meets none of its own. Each incident applies its effects to the company at once,
    /// and its entry, written by its own template, is known to the company's factions.
    /// </summary>
    private void MeetIncidents()
    {
        if (!_incidents.Any)
        {
            return;
        }

        foreach (string id in _companies.Select(c => c.Id).ToList())
        {
            if (_companies.WithId(id) is { } company && company.Members.Any(_states.Acts) && !MarchesWithAnArmy(company))
            {
                Meet(company);
            }
        }
    }

    private void Meet(Company company)
    {
        var subject = new IncidentSubject(company.Id, company.Name, company.Position, KnowersOf(company, []))
        {
            Sides = [.. company.Members.Where(_states.Acts).Select(_states.SideOf).Distinct()],
        };
        if (_incidents.Draw(subject, _random, Tick) is not { } incident)
        {
            return;
        }

        var meeting = new IncidentMeeting(subject, company, [.. subject.Factions]);
        foreach (var effect in incident.Effects)
        {
            Apply(effect, meeting);
        }

        List<(string Slot, string Value)> values = [(ChronicleSlots.Subject, subject.Name), .. WhereSlots(subject.Position)];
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
            case AdjustCompanyPool adjust:
                foreach (var character in Whom(adjust.Who, meeting))
                {
                    _pools.Nudge(character.Id, adjust.Pool, adjust.By, AdjustCompanyPool.Floor);
                }

                break;
            case Delay delay:
                DelayNextDay(meeting.Subject, delay.Days);
                break;
            case GiveAway:
                meeting.KnownTo.AddRange(GiveAwayToTheOtherSide(meeting.Company));
                break;
            case Learn learn:
                LearnOfTheNearestFoe(meeting.Subject, learn.Reach);
                break;
            default:
                throw new NotSupportedException($"An incident cannot apply a {effect.GetType().Name} yet.");
        }
    }

    /// <summary>The members who act that an effect acts on: all of them, or the one drawn for the incident.</summary>
    private IEnumerable<Character> Whom(IncidentMembers who, IncidentMeeting meeting)
    {
        var acting = ActingMembers.Of(meeting.Company, Scenario, _states.Acts).ToList();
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
    /// An incident being met: by whom, the company it is, the factions that will know its entry, and the member drawn for
    /// its effects that act on one, once one is.
    /// </summary>
    private sealed record IncidentMeeting(IncidentSubject Subject, Company Company, List<string> KnownTo)
    {
        public Character? Member { get; set; }
    }
}
