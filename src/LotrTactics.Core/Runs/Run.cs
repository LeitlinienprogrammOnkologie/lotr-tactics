using LotrTactics.Core.Calendars;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// One play-through of a scenario. Tick 0 is the scenario's start date, and each tick is one day on the
/// scenario's calendar. Everything a run does is a pure function of its scenario and seed (ADR-0004).
/// </summary>
public sealed class Run
{
    private Run(Scenario scenario, ulong seed)
    {
        Scenario = scenario;
        Seed = seed;
        Date = scenario.Start;
        Write(scenario.Templates.Start);
    }

    public Scenario Scenario { get; }

    public ulong Seed { get; }

    /// <summary>The current tick: the one <see cref="Step"/> simulates next, or the last one once the run is over.</summary>
    public int Tick { get; private set; }

    /// <summary>The calendar date of <see cref="Tick"/>.</summary>
    public CalendarDate Date { get; private set; }

    public Chronicle Chronicle { get; } = new();

    /// <summary>The id of the end condition that ended the run, or null while it is still going.</summary>
    public string? EndedBy { get; private set; }

    public bool IsOver => EndedBy is not null;

    /// <summary>Starts a run on its scenario's start date. The chronicle holds the start entry.</summary>
    public static Run Start(Scenario scenario, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        return new Run(scenario, seed);
    }

    /// <summary>Plays a run from its start date until it ends.</summary>
    public static Run Complete(Scenario scenario, ulong seed)
    {
        var run = Start(scenario, seed);
        while (!run.IsOver)
        {
            run.Step();
        }

        return run;
    }

    /// <summary>
    /// Simulates the current tick, then checks the end conditions. If one holds, the run ends on this tick
    /// with that condition's closing entry. Otherwise the run moves on to the next day.
    /// </summary>
    /// <exception cref="InvalidOperationException">The run is over.</exception>
    public void Step()
    {
        if (IsOver)
        {
            throw new InvalidOperationException($"The run ended on tick {Tick} ({EndedBy}) and cannot step further.");
        }

        foreach (var condition in Scenario.EndConditions)
        {
            if (Holds(condition))
            {
                EndedBy = condition.Id;
                Write(condition.Template);
                return;
            }
        }

        Tick++;
        Date = Scenario.Calendar.NextDay(Date);
    }

    private bool Holds(EndCondition condition) =>
        condition switch
        {
            DateEndCondition date => Date >= date.Date,
            _ => throw new NotSupportedException($"End condition '{condition.Id}' is a {condition.GetType().Name}, which runs cannot check yet."),
        };

    private void Write(ChronicleTemplate template)
    {
        string date = Scenario.Calendar.Format(Date);
        Chronicle.Add(new ChronicleEntry(Tick, date, template.Render((ChronicleSlots.Date, date))));
    }
}
