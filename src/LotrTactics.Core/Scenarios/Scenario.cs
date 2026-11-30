using LotrTactics.Core.Calendars;
using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The data a run starts from (design §2). So far that is the calendar, the start date, the chronicle
/// templates and the end conditions. The engine adds nothing of its own (ADR-0005).
/// </summary>
public sealed record Scenario(
    string Name,
    Calendar Calendar,
    CalendarDate Start,
    ScenarioTemplates Templates,
    IReadOnlyList<EndCondition> EndConditions);

/// <summary>The chronicle templates for events that belong to the scenario as a whole.</summary>
/// <param name="Start">The run's opening entry. Slot: <c>{date}</c>.</param>
public sealed record ScenarioTemplates(ChronicleTemplate Start);

/// <summary>
/// An extra way the scenario can end a run, checked at the end of every tick in the order the scenario
/// lists them. The first that holds ends the run, and its template writes the chronicle's closing entry.
/// </summary>
public abstract record EndCondition(string Id, ChronicleTemplate Template);

/// <summary>Holds once the run's date has reached <paramref name="Date"/>. Template slot: <c>{date}</c>.</summary>
public sealed record DateEndCondition(string Id, CalendarDate Date, ChronicleTemplate Template) : EndCondition(Id, Template);
