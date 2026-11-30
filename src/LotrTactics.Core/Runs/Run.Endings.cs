using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>The ending rule in a run (design §10): last stands, and the stall rule.</summary>
public sealed partial class Run
{
    private readonly EndingRuleCheck _endingRule;

    /// <summary>
    /// The tick on which <paramref name="side"/>'s last stand opened, or null if it has none open: it has an active
    /// character, or has never had one.
    /// </summary>
    public int? LastStandOf(Side side) => _endingRule.LastStandOf(side);

    /// <summary>
    /// Checks the ending rule at the end of the tick. If it ends the run, records how and writes the closing entry, which
    /// every faction knows.
    /// </summary>
    /// <returns>Whether the run is over.</returns>
    private bool EndsByEndingRule()
    {
        if (_endingRule.OneTick(Tick) is not { } ending)
        {
            return false;
        }

        EndedBy = ending;
        Write(Scenario.EndingRule.TemplateOf(ending)!, EveryFaction);
        Fate.Close();
        return true;
    }
}
