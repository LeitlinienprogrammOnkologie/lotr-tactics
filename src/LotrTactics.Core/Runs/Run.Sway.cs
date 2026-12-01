using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The end of the day's sway (design §8): everything that moves a faction's disposition at the end of a day, in a fixed
/// order. Each step moves dispositions through <see cref="FactionDispositions.Shift"/> and writes every change of side it
/// brings. It comes once every change of state, capture and succession the day brings is settled, and before the end
/// conditions, so a change of side made here takes effect from the next day.
/// </summary>
public sealed partial class Run
{
    /// <summary>
    /// Settles the day's sway. Its steps go in a fixed order: harm to the places factions care about, then the envoys'
    /// persuasion contests (<see cref="Envoys"/>), then the leaders' pull. So far only the envoys' step is built.
    /// </summary>
    private void SettleSway()
    {
        // 1. Harm to the places factions care about (ticket 07) goes first.
        SettleEnvoys();

        // 3. The leaders' pull (ticket 04) goes last.
    }

    /// <summary>
    /// Moves each faction an envoy won a persuasion contest with towards the envoy's side by the scenario's envoy shift
    /// (<see cref="Scenarios.SwayRules.EnvoyShift"/>), in the order the contests were made, and writes each change of side.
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
}
