using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Factions swayed at the end of the day (design §5, §8): everything that moves a faction's disposition at the end of a
/// day, in a fixed order. Each step moves dispositions through <see cref="FactionDispositions.Shift"/> and writes every
/// change of side it brings.
/// </summary>
public sealed partial class Run
{
    /// <summary>
    /// Moves factions' dispositions at the end of the day, once every change of state and leader the day brings is
    /// settled and before the end conditions. Its steps go in a fixed order: harm to the places factions care about, then
    /// the envoys' persuasion contests (<see cref="SettleEnvoys"/>), then each faction's leader's pull
    /// (<see cref="PullByLeaders"/>). Each change of side is written as it happens, known to every faction, and takes
    /// effect from the next day.
    /// </summary>
    private void SettleSway()
    {
        // 1. Harm to the places factions care about (ticket 07) goes first.
        SettleEnvoys();
        PullByLeaders();
    }

    /// <summary>
    /// Moves each faction an envoy won a persuasion contest with (<see cref="Envoys"/>) towards the envoy's side by the
    /// scenario's envoy shift (<see cref="Scenarios.SwayRules.EnvoyShift"/>), in the order the contests were made.
    /// </summary>
    private void SettleEnvoys()
    {
        foreach (var win in Envoys.OneTick(Now))
        {
            int shift = Scenario.Sway.EnvoyShift;
            if (_dispositions.Shift(win.Faction, win.Toward == Side.Good ? shift : -shift, Tick) is { } change)
            {
                Write(change);
            }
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
            if (by != 0 && _dispositions.Shift(faction.Id, by, Tick) is { } change)
            {
                Write(change);
            }
        }
    }
}
