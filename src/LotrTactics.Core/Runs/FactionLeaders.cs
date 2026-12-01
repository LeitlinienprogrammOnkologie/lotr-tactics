using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="To"/> took over the leadership of <paramref name="Faction"/> from
/// <paramref name="From"/>, who had been killed or had left for good (design §5). Plain data, so a run's successions
/// can be written out (ADR-0004).
/// </summary>
/// <param name="From">The id of the leader who was succeeded.</param>
/// <param name="To">The id of the new leader: the next character in the faction's line who is alive and hasn't left for good.</param>
public sealed record Succession(int Tick, string Faction, string From, string To);

/// <summary>
/// Who leads each faction in a run (design §5): at first, the leaders the scenario gives (<see cref="Factions.Faction.Leader"/>).
/// A faction the scenario gives no leader has none. <see cref="Settle"/> is the one way a leader changes.
/// </summary>
internal sealed class FactionLeaders
{
    private readonly Scenario _scenario;
    private readonly Dictionary<string, string?> _leaders = new(StringComparer.Ordinal);

    public FactionLeaders(Scenario scenario)
    {
        _scenario = scenario;
        foreach (var faction in scenario.Factions)
        {
            _leaders.Add(faction.Id, faction.Leader);
        }
    }

    /// <summary>The id of the character who leads <paramref name="faction"/> now, or null if no one does.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public string? Of(string faction) =>
        _leaders.TryGetValue(faction, out string? leader)
            ? leader
            : throw new KeyNotFoundException($"The scenario has no faction '{faction}'.");

    /// <summary>
    /// The side <paramref name="faction"/>'s leader pulls its disposition toward (design §5):
    /// <list type="bullet">
    /// <item>while they are active, the side the faction started on, so that a faction swayed off it comes back once its
    /// leader is free; or, for a faction that started neutral, the side it is on now, so that a leader holds a faction
    /// that was won on the side it joined, and pulls a faction that was never won nowhere;</item>
    /// <item>once they are corrupted, the side they switched to (<see cref="CharacterStates.SideOf"/>);</item>
    /// <item>while they are dominated, their dominator's side (<see cref="CharacterStates.DominatorOf"/>).</item>
    /// </list>
    /// It is neutral, a pull toward nowhere, for a leader who is otherwise subdued, such as captured, or has given up, and
    /// for a faction with no leader.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Side PullsToward(string faction, CharacterStates states) =>
        Of(faction) is not { } leader ? Side.Neutral
        : states.DominatorOf(leader) is { } dominator ? states.SideOf(dominator)
        : states.Of(leader) == CharacterState.Active ? ActiveLeaderPullsToward(faction, leader, states)
        : states.Acts(leader) ? states.SideOf(leader)
        : Side.Neutral;

    /// <summary>
    /// The side the active <paramref name="leader"/> of <paramref name="faction"/> pulls it toward: the side it started
    /// on, or if it started neutral, the side it is on now, which is their own (<see cref="CharacterStates.SideOf"/>).
    /// </summary>
    private Side ActiveLeaderPullsToward(string faction, string leader, CharacterStates states) =>
        _scenario.Faction(faction).StartingSide is var started and not Side.Neutral ? started : states.SideOf(leader);

    /// <summary>
    /// Hands the leadership of every faction, in the scenario's order, whose leader has been killed or has left
    /// for good (<see cref="CharacterStates.IsForGood"/>) to the next character in its line of succession who is
    /// neither, skipping those who are. A faction with no one left in its line has no leader from then on. A leader in
    /// any other state, such as captured or corrupted, stays the leader.
    /// </summary>
    /// <returns>The successions, in the scenario's faction order. A line running out is none.</returns>
    public List<Succession> Settle(CharacterStates states, int tick)
    {
        var successions = new List<Succession>();
        foreach (var faction in _scenario.Factions)
        {
            if (_leaders[faction.Id] is not { } leader || !states.IsForGood(leader))
            {
                continue;
            }

            string? successor = faction.LineOfSuccession
                .Prepend(faction.Leader!)
                .SkipWhile(s => !string.Equals(s, leader, StringComparison.Ordinal))
                .Skip(1)
                .FirstOrDefault(s => !states.IsForGood(s));
            _leaders[faction.Id] = successor;
            if (successor is not null)
            {
                successions.Add(new Succession(tick, faction.Id, leader, successor));
            }
        }

        return successions;
    }
}
