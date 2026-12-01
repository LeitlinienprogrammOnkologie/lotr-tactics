using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>Factions swayed at the end of the day (design §5, §8).</summary>
public sealed partial class Run
{
    /// <summary>
    /// Moves factions' dispositions at the end of the day, once every change of state and leader the day brings is
    /// settled and before the end conditions: each faction's leader pulls it (<see cref="PullByLeaders"/>). Each change of
    /// side is written as it happens, known to every faction, and takes effect from the next day.
    /// </summary>
    private void SettleSway()
    {
        PullByLeaders();
    }

    /// <summary>
    /// Moves each faction's disposition, in the scenario's order, by the scenario's leader's pull
    /// (<see cref="Scenarios.SwayRules.LeaderPull"/>) toward the side its leader pulls to
    /// (<see cref="FactionLeaders.PullsToward"/>), stopping at ±100. A fixed faction never moves.
    /// </summary>
    private void PullByLeaders()
    {
        int pull = Scenario.Sway.LeaderPull;
        if (pull == 0)
        {
            return;
        }

        foreach (var faction in Scenario.Factions)
        {
            int by = _leaders.PullsToward(faction.Id, _states) switch
            {
                Side.Good => pull,
                Side.Evil => -pull,
                _ => 0,
            };
            if (by != 0 && _dispositions.Shift(faction.Id, by, Tick) is { } change)
            {
                Write(change);
            }
        }
    }
}
