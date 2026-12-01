using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Runs;

/// <summary>A run's faction leaders and their succession (design §5).</summary>
public sealed partial class Run
{
    private readonly List<Succession> _successions = [];

    /// <summary>Every faction leader succeeded so far, in the order it happened.</summary>
    public IReadOnlyList<Succession> Successions => _successions;

    /// <summary>
    /// The id of the character who leads <paramref name="faction"/> now, or null if it has no leader: the scenario gave
    /// it none, or no one is left in its line of succession. A leader killed or gone from Middle-earth during a tick is
    /// succeeded at the end of it (<see cref="SimulateTick"/>), so until then they are still named here.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public string? LeaderOf(string faction) => _leaders.Of(faction);

    /// <summary>
    /// Hands the leadership of every faction whose leader was killed or left Middle-earth to the next in its line
    /// (<see cref="FactionLeaders.Settle"/>), and writes each succession, known to every faction.
    /// </summary>
    private void SettleSuccessions()
    {
        foreach (var succession in _leaders.Settle(_states, Tick))
        {
            _successions.Add(succession);
            Write(
                Scenario.Templates.Succession!,
                EveryFaction,
                (ChronicleSlots.Faction, Scenario.Faction(succession.Faction).Name),
                (ChronicleSlots.Character, Scenario.Character(succession.To).Name));
        }
    }
}
