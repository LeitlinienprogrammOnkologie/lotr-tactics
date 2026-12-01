using LotrTactics.Core.Runs;

namespace LotrTactics.Cli;

/// <summary>Ticks of a run as dates on its scenario's calendar.</summary>
internal static class RunDates
{
    /// <summary>The date of <paramref name="tick"/> in <paramref name="run"/>, such as "25 September 3018".</summary>
    public static string DateOf(Run run, int tick)
    {
        var calendar = run.Scenario.Calendar;
        var date = run.Scenario.Start;
        for (int t = 0; t < tick; t++)
        {
            date = calendar.NextDay(date);
        }

        return calendar.Format(date);
    }
}
