using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The ending rule of a run (design §10), checked at the end of every tick: the last stand of each side, and the stall
/// rule. Only named characters on a side count, and only while they are in play for it (<see cref="StateRules.Acts"/>):
/// active, or corrupted and so on the side they switched to. Neutrals never hold a last stand open. A side's last stand
/// opens on the first tick it has no character in play, after having had one; a side no character has stood for never
/// falls. Whatever gives it a character in play again, such as an escape, a corruption or a faction swayed to it, closes
/// its last stand, and it can fall again later. Sides are counted as they are at the end of each tick
/// (<see cref="CharacterStates.SideOf"/>), so a side that gains its first character during a run, as a faction joins it,
/// can fall from then on, and one whose characters' faction falls back to neutral can fall (spec "What a change of side
/// does").
/// </summary>
internal sealed class EndingRuleCheck
{
    private readonly EndingRule _rule;
    private readonly Scenario _scenario;
    private readonly CharacterStates _states;
    private readonly FactionDispositions _sides;
    private readonly Dictionary<Side, bool> _hasStood = [];
    private readonly Dictionary<Side, int> _lastStands = [];

    /// <param name="sides">The scenario's sides and the hostility between them as it is now.</param>
    public EndingRuleCheck(Scenario scenario, CharacterStates states, FactionDispositions sides)
    {
        _rule = scenario.EndingRule;
        _scenario = scenario;
        _states = states;
        _sides = sides;
        foreach (var side in Sides)
        {
            _hasStood[side] = HasCharacterInPlay(side);
        }
    }

    /// <summary>The tick <paramref name="side"/>'s last stand opened on, or null if it has none open.</summary>
    public int? LastStandOf(Side side) => _lastStands.TryGetValue(side, out int since) ? since : null;

    /// <summary>
    /// Opens or closes last stands as the sides stand at the end of <paramref name="tick"/>, then gives the ending the
    /// rule brings on this tick, or null if the run goes on. A last stand that closes with its side still empty gives the
    /// side hostile to it the win, or a draw if that side has no character in play either; when both close on one tick,
    /// that is a draw. Sides are checked in declaration order. Otherwise, the stall rule ends the run as undecided once no character has changed state for as long
    /// as it waits since the last change, or since the start.
    /// </summary>
    public string? OneTick(int tick)
    {
        foreach (var side in Sides)
        {
            if (HasCharacterInPlay(side))
            {
                _hasStood[side] = true;
                _lastStands.Remove(side);
            }
            else if (_hasStood[side])
            {
                _lastStands.TryAdd(side, tick);
            }
        }

        foreach (var side in Sides)
        {
            if (_lastStands.TryGetValue(side, out int since) && tick - since >= _rule.LastStandDays)
            {
                // For now a scenario has exactly two sides, hostile to each other, so one is left to win.
                var other = _sides.HostileTo(side).Single();
                return HasCharacterInPlay(other) ? EndingRule.Wins(other) : EndingRule.Draw;
            }
        }

        int lastChange = _states.Changes.Count == 0 ? 0 : _states.Changes[^1].Tick;
        return tick - lastChange >= _rule.StallDays ? EndingRule.Undecided : null;
    }

    /// <summary>The scenario's sides, in declaration order.</summary>
    private IReadOnlyList<Side> Sides => _sides.Declared;

    /// <summary>Whether a character is in play for <paramref name="side"/>: one who acts, and is on it now.</summary>
    private bool HasCharacterInPlay(Side side) =>
        _scenario.Characters.Any(c => _states.Acts(c.Id) && _states.SideOf(c.Id) == side);
}
