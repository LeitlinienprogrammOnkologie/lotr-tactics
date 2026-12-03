using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>A run's sway phase (design §5, §8): what moves factions' dispositions at the end of each day.</summary>
public sealed partial class Run
{
    /// <summary>
    /// Settles the day's sway, once every change of state and leader the day brings is settled (its battles, anchors,
    /// captures and successions) and before the end conditions, in a fixed order (design §8): first harm to the places
    /// factions care about (<see cref="HarmPlacesCaredAbout"/>), then the envoys' persuasion contests
    /// (<see cref="SettleEnvoys"/>), then each faction's leader pulls it (<see cref="PullByLeaders"/>). Each change of
    /// side is written as it happens, known to every faction, and takes effect from the next day. Harm and the envoys'
    /// contests are settled on the day as it stood before the phase, so a change of side harm brings doesn't change
    /// whom an envoy argues for or against until the next day.
    /// </summary>
    private void SettleSway()
    {
        var wins = Envoys.OneTick(Now);
        HarmPlacesCaredAbout();
        SettleEnvoys(wins);
        PullByLeaders();
    }

    /// <summary>
    /// Moves each faction's disposition, in the scenario's order, by the day's harm to the places it cares about
    /// (<see cref="Harm"/>), read from the day as it stood before the sway phase. A fixed faction never moves.
    /// </summary>
    private void HarmPlacesCaredAbout()
    {
        int today = _captures.Count;
        while (today > 0 && _captures[today - 1].Tick == Tick)
        {
            today--;
        }

        foreach (var (faction, by) in Harm.OneTick(Now, _captures[today..]))
        {
            Sway(faction, by);
        }
    }

    /// <summary>
    /// Moves each faction an envoy won a persuasion contest with (<see cref="Envoys"/>) towards the envoy's side by the
    /// scenario's envoy shift (<see cref="Scenarios.SwayRules.EnvoyShift"/>), in the order the contests were made.
    /// </summary>
    /// <param name="wins">The envoys' won contests of the day (<see cref="Envoys.OneTick"/>).</param>
    private void SettleEnvoys(List<EnvoyWin> wins)
    {
        int shift = Scenario.Sway.EnvoyShift;
        foreach (var win in wins)
        {
            Sway(win.Faction, _dispositions.Toward(win.Toward, shift));
        }
    }

    /// <summary>
    /// Moves each faction's disposition, in the scenario's order, by the scenario's leader's pull
    /// (<see cref="Scenarios.SwayRules.LeaderPull"/>) toward the side its leader pulls to
    /// (<see cref="FactionLeaders.PullsToward"/>), and so away from every side hostile to that one, each disposition
    /// stopping at ±100. A fixed faction never moves.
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
            var by = _dispositions.Toward(_leaders.PullsToward(faction.Id, _states, _dispositions), pull);
            if (!by.IsNone)
            {
                Sway(faction.Id, by);
            }
        }
    }

    /// <summary>
    /// Moves <paramref name="faction"/>'s dispositions by <paramref name="by"/> (<see cref="FactionDispositions.Shift"/>),
    /// unless it is fixed, and writes the change of side it brings, if any.
    /// </summary>
    private void Sway(string faction, Dispositions by)
    {
        if (_dispositions.Shift(faction, by, Tick) is { } change)
        {
            Write(change);
        }
    }
}
