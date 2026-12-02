using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The last stands of a run's sides (design §10, ADR-0003), over any number of sides. A side can fall once it has had a
/// character in play; a side no one has stood for never falls, and one that gains its first character during a run can
/// fall from then on. Its last stand opens on the first tick it has no character in play, and anything that gives it one
/// again during the last stand closes it, so it can fall again later. A last stand that has lasted its days with the side
/// still empty closes, and the side has fallen, for the rest of the run.
/// </summary>
/// <remarks>
/// A side that falls can end the run. The sides that can fall and have not fallen still stand. Once one or none still
/// stands, the run ends: the one left wins if it has a character in play, and otherwise, as when every side falls on one
/// tick or a last stand closes while every other side is empty too, it is a draw. While two or more still stand, even if
/// one of them is in its own last stand, the run goes on. With two sides hostile to each other this is the rule the
/// engine has always had: the side whose last stand closes leaves the other the win, or a draw if it is empty too.
/// </remarks>
internal sealed class LastStands
{
    private readonly IReadOnlyList<Side> _sides;
    private readonly int _days;
    private readonly Func<Side, bool> _inPlay;
    private readonly HashSet<Side> _haveStood = [];
    private readonly HashSet<Side> _fallen = [];
    private readonly Dictionary<Side, int> _open = [];

    /// <param name="sides">The scenario's declared sides, in declaration order.</param>
    /// <param name="days">How many days after the tick it opens on a last stand closes: 0 closes it that same tick.</param>
    /// <param name="inPlay">Whether a side has a character in play now. The sides that do when the run starts have stood.</param>
    public LastStands(IReadOnlyList<Side> sides, int days, Func<Side, bool> inPlay)
    {
        _sides = sides;
        _days = days;
        _inPlay = inPlay;
        foreach (var side in sides.Where(inPlay))
        {
            _haveStood.Add(side);
        }
    }

    /// <summary>
    /// The tick <paramref name="side"/>'s last stand opened on, if it has one open or fell when it closed, or null.
    /// </summary>
    public int? Of(Side side) => _open.TryGetValue(side, out int since) ? since : null;

    /// <summary>Whether <paramref name="side"/>'s last stand has closed with it still empty.</summary>
    public bool HasFallen(Side side) => _fallen.Contains(side);

    /// <summary>
    /// Opens and closes last stands as the sides stand at the end of <paramref name="tick"/>, and gives the ending it
    /// brings, a side's win (<see cref="EndingRule.Wins"/>) or <see cref="EndingRule.Draw"/>, or null if the run goes on.
    /// </summary>
    public string? OneTick(int tick)
    {
        bool fell = false;
        foreach (var side in _sides.Where(s => !_fallen.Contains(s)))
        {
            if (_inPlay(side))
            {
                _haveStood.Add(side);
                _open.Remove(side);
            }
            else if (_haveStood.Contains(side))
            {
                _open.TryAdd(side, tick);
                if (tick - _open[side] >= _days)
                {
                    _fallen.Add(side);
                    fell = true;
                }
            }
        }

        if (!fell)
        {
            return null;
        }

        var standing = _sides.Where(s => _haveStood.Contains(s) && !_fallen.Contains(s)).ToList();
        return standing switch
        {
            [] => EndingRule.Draw,
            [var last] => _inPlay(last) ? EndingRule.Wins(last) : EndingRule.Draw,
            _ => null,
        };
    }
}
