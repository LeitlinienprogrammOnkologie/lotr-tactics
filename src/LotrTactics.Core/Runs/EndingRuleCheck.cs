using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The ending rule of a run (design §10), checked at the end of every tick: the last stands of the sides
/// (<see cref="LastStands"/>), and the stall rule. Only named characters on a side count, and only while they are in play
/// for it (<see cref="StateRules.Acts"/>): active, or corrupted and so on the side they switched to. Neutrals never hold a
/// last stand open. Sides are counted as they are at the end of each tick (<see cref="CharacterStates.SideOf(string)"/>), so a
/// side that gains its first character during a run, as a faction joins it, can fall from then on, and one whose
/// characters' faction falls back to neutral can fall (spec "What a change of side does").
/// </summary>
internal sealed class EndingRuleCheck
{
    private readonly EndingRule _rule;
    private readonly Scenario _scenario;
    private readonly CharacterStates _states;
    private readonly LastStands _lastStands;
    private readonly WorkCounter _work;

    /// <summary>Whether a side has a character in play, as found out since anything that follows from last changed.</summary>
    private readonly Dictionary<Side, bool> _inPlay = [];
    private int _inPlayAsOf;

    /// <param name="sides">The scenario's sides as the run has them.</param>
    /// <param name="work">Counts the characters looked at to see whether a side still has one in play.</param>
    public EndingRuleCheck(Scenario scenario, CharacterStates states, FactionDispositions sides, WorkCounter work)
    {
        _work = work;
        _rule = scenario.EndingRule;
        _scenario = scenario;
        _states = states;
        // Which sides stand at the start is no work of simulating a day.
        _lastStands = work.Uncounted(() => new LastStands(sides.Declared, _rule.LastStandDays, HasCharacterInPlay));
    }

    /// <summary>
    /// The tick <paramref name="side"/>'s last stand opened on, if it has one open or fell when it closed, or null.
    /// </summary>
    public int? LastStandOf(Side side) => _lastStands.Of(side);

    /// <summary>
    /// Opens or closes last stands as the sides stand at the end of <paramref name="tick"/>, then gives the ending the
    /// rule brings on this tick, or null if the run goes on: the win of the one side left standing, or a draw if none is,
    /// or if the one left has no character in play (<see cref="LastStands.OneTick"/>). Otherwise, the stall rule ends the
    /// run as undecided once no character has changed state for as long as it waits since the last change, or since the
    /// start.
    /// </summary>
    public string? OneTick(int tick)
    {
        if (_lastStands.OneTick(tick) is { } ending)
        {
            return ending;
        }

        int lastChange = _states.Changes.Count == 0 ? 0 : _states.Changes[^1].Tick;
        return tick - lastChange >= _rule.StallDays ? EndingRule.Undecided : null;
    }

    /// <summary>Whether a character is in play for <paramref name="side"/>: one who acts, and is on it now.</summary>
    private bool HasCharacterInPlay(Side side)
    {
        if (_inPlayAsOf != _states.Version)
        {
            _inPlay.Clear();
            _inPlayAsOf = _states.Version;
        }

        if (!_inPlay.TryGetValue(side, out bool inPlay))
        {
            inPlay = _scenario.Characters.Any(c =>
            {
                _work.CheckedCharacter();
                return _states.Acts(c.Id) && _states.SideOf(c.Id) == side;
            });
            _inPlay.Add(side, inPlay);
        }

        return inPlay;
    }
}
