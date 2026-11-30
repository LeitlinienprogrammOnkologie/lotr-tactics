using System.Globalization;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;

namespace LotrTactics.Cli;

/// <summary>
/// The run summary of Fate's points (design §3): the budget and the points spent, refunded, locked and unused, then what
/// became of each placement, in the order Fate made them.
/// </summary>
internal static class FateReport
{
    public static void Write(Run run, TextWriter output)
    {
        var fate = run.Fate;
        output.Write(
            $"Fate points: budget {Points(fate.Budget)}, spent {Points(fate.Spent)}, refunded {Points(fate.Refunded)}, " +
            $"locked {Points(fate.Locked)}, unused {Points(fate.Free)}.\n");
        foreach (var placement in fate.Placements)
        {
            output.Write($"{FateOptions.Format(placement.Placement)} {Outcome(run, placement)}.\n");
        }
    }

    private static string Outcome(Run run, PlacementRecord placement)
    {
        string cost = Points(placement.Cost);
        var roll = run.AnchorRolls.FirstOrDefault(r => string.Equals(r.Anchor, placement.Placement.Anchor, StringComparison.Ordinal));
        return placement.State switch
        {
            PlacementState.Spent =>
                $"spent {cost} on {On(run, roll!.Tick)}, when the anchor rolled at {Percent(roll.Probability)} and {(roll.Fired ? "fired" : "missed")}",
            PlacementState.Refunded => $"refunded {cost} on {On(run, placement.SettledOn!.Value)}",
            PlacementState.Locked => $"locked {cost}: the anchor never rolled",
            PlacementState.TooLate when roll is not null && roll.Tick <= placement.Placement.Tick =>
                $"came too late and cost nothing: the anchor rolled on {On(run, roll.Tick)}",
            PlacementState.TooLate => $"came too late and cost nothing: the run ended on {On(run, run.Tick)}",
            PlacementState.OverBudget =>
                $"cost nothing and had no effect: its {cost} points were not free on tick {placement.Placement.Tick}, because a withdrawal came after its anchor rolled",
            _ => $"is {placement.State.ToString().ToLowerInvariant()}",
        };
    }

    /// <summary>A tick as its date on the scenario's calendar, with the tick, such as "25 September 3018 (tick 2)".</summary>
    private static string On(Run run, int tick)
    {
        var calendar = run.Scenario.Calendar;
        var date = run.Scenario.Start;
        for (int t = 0; t < tick; t++)
        {
            date = calendar.NextDay(date);
        }

        return $"{calendar.Format(date)} (tick {tick})";
    }

    private static string Points(decimal points) => points.ToString("0.############", CultureInfo.InvariantCulture);

    private static string Percent(double probability) =>
        ((decimal)probability * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";
}
