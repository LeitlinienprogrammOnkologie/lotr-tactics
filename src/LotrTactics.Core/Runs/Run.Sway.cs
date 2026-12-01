using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>A run's sway phase (design §5, §8): what moves factions' dispositions at the end of each day.</summary>
public sealed partial class Run
{
    /// <summary>
    /// Settles the day's sway, once every change of state and leader the day brings is settled (its battles, anchors,
    /// captures and successions) and before the end conditions, in a fixed order (design §8): first harm to the places
    /// factions care about (<see cref="HarmPlacesCaredAbout"/>), then each faction's leader pulls it
    /// (<see cref="PullByLeaders"/>). Each change of side is written as it happens, known to every faction, and takes
    /// effect from the next day.
    /// </summary>
    private void SettleSway()
    {
        HarmPlacesCaredAbout();
        PullByLeaders();
    }

    /// <summary>
    /// Moves each faction's disposition, in the scenario's order, by the day's harm to the places it cares about
    /// (<see cref="Harm"/>), read from the day as it stood before the sway phase. A fixed faction never moves.
    /// </summary>
    private void HarmPlacesCaredAbout()
    {
        foreach (var (faction, by) in Harm.OneTick(Now, [.. _captures.Where(c => c.Tick == Tick)]))
        {
            Sway(faction, by);
        }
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
            if (by != 0)
            {
                Sway(faction.Id, by);
            }
        }
    }

    /// <summary>
    /// Moves <paramref name="faction"/>'s disposition by <paramref name="by"/> (<see cref="FactionDispositions.Shift"/>),
    /// unless it is fixed, and writes the change of side it brings, if any.
    /// </summary>
    private void Sway(string faction, int by)
    {
        if (_dispositions.Shift(faction, by, Tick) is { } change)
        {
            Write(change);
        }
    }
}
