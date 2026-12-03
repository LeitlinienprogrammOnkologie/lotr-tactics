namespace LotrTactics.Core.Runs;

/// <summary>The ending rule in a run (design §10): last stands, and the stall rule.</summary>
public sealed partial class Run
{
    private readonly EndingRuleCheck _endingRule;

    /// <summary>
    /// The tick on which the last stand of the side with the id <paramref name="side"/> opened, if it has one open or
    /// fell when it closed, or null: it has a character in play, or has never had one.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario declares no side with this id.</exception>
    public int? LastStandOf(string side) => _endingRule.LastStandOf(Scenario.Sides.Named(side));

    /// <summary>
    /// Checks the ending rule at the end of the tick. If it ends the run, records how, and the verdict if a side wins a war
    /// that had none (<see cref="SettleVerdictBy"/>), and writes the closing entry, which every faction knows.
    /// </summary>
    /// <returns>Whether the run is over.</returns>
    private bool EndsByEndingRule()
    {
        if (_endingRule.OneTick(Tick) is not { } ending)
        {
            return false;
        }

        EndedBy = ending;
        SettleVerdictBy(ending);
        Write(Scenario.EndingRule.TemplateOf(ending)!, EveryFaction);
        Fate.Close();
        return true;
    }
}
