using LotrTactics.Core.Scenarios;
using LotrTactics.Core.Verdicts;

namespace LotrTactics.Core.Runs;

/// <summary>The verdict in a run (design §10, ADR-0003, amended): the side its war is decided for, while it plays on.</summary>
public sealed partial class Run
{
    /// <summary>
    /// The run's verdict: the side its war was decided for, by what and on which tick. Null while the war is undecided, and
    /// always in a scenario without verdict conditions. Once recorded it never changes, and the run plays on to its ending.
    /// </summary>
    public Verdict? Verdict { get; private set; }

    /// <summary>
    /// Records the verdict of the first verdict condition, in the scenario's order, whose conditions all hold at the end of
    /// the day, unless the run has one already. Its entry is known to every faction.
    /// </summary>
    private void SettleVerdict()
    {
        if (Verdict is null && Scenario.Verdicts.FirstOrDefault(v => _anchors.Hold(v.Conditions, Now)) is { } decided)
        {
            Verdict = new Verdict(decided.Id, decided.Side, Tick);
            Write(decided.Template, EveryFaction);
        }
    }

    /// <summary>
    /// Records the verdict of a war the ending rule decides with <paramref name="ending"/>: the side it leaves standing, if
    /// it leaves one, unless the run has a verdict already or its scenario has no verdict conditions. The ending's own entry
    /// tells it, so it writes none.
    /// </summary>
    private void SettleVerdictBy(string ending)
    {
        if (Verdict is null && Scenario.Verdicts.Count > 0 && Scenario.EndingRule.WinnerOf(ending) is { } winner)
        {
            Verdict = new Verdict(ending, winner, Tick);
        }
    }
}
