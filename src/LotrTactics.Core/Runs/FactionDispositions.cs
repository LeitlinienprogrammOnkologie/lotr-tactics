using LotrTactics.Core.Armies;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Each faction's dispositions and side in a run (design §5), and the hostility between sides: at first, the scenario's,
/// each faction on the side its dispositions give (<see cref="Sides.SideAt"/>). This is the one place a faction's
/// dispositions move (<see cref="Shift"/>), the one place hostility changes (<see cref="SetHostility"/>), and the one
/// place a faction's side, and whether two sides are hostile, are read from: everything in a run that depends on a
/// faction's side, its members', its armies' or its places', or on hostility, reads it here as it is now, so a change of
/// side or of hostility takes effect everywhere at once (spec "When it takes effect"). A fixed faction's never move.
/// </summary>
internal sealed class FactionDispositions
{
    private readonly Dictionary<string, Standing> _factions = new(StringComparer.Ordinal);
    private readonly List<SideChange> _changes = [];
    private readonly List<HostilityChange> _hostilityChanges = [];
    private readonly WorkCounter _work;

    private Sides _sides;

    /// <summary>
    /// Whether each declared side is hostile to each other now, by their indexes, the rows one after another. No rule asks
    /// about anything as often, so it is worked out once for as long as it holds.
    /// </summary>
    private bool[] _hostile;

    /// <summary>The moves toward a side worked out since hostility last changed. There are only a few.</summary>
    private readonly List<(Side Side, int Points, Dispositions Move)> _moves = [];

    /// <param name="work">Counts the sides compared and the dispositions worked out.</param>
    public FactionDispositions(Scenario scenario, WorkCounter work)
    {
        _work = work;

        _sides = scenario.Sides;
        _hostile = HostileAmong(_sides);
        foreach (var faction in scenario.Factions)
        {
            var started = _sides.SideAt(faction.Dispositions);
            _factions[faction.Id] = new Standing(faction.Dispositions, started, faction.Fixed, started);
        }
    }

    /// <summary>The scenario's sides, in declaration order.</summary>
    public IReadOnlyList<Side> Declared => _sides.Declared;

    /// <summary>The pairs of sides hostile to each other now (<see cref="Sides.Hostility"/>).</summary>
    public IReadOnlyList<HostilePair> Hostility => _sides.Hostility;

    /// <summary>
    /// Whether <paramref name="side"/> and <paramref name="other"/> are hostile to each other now. Neutral is hostile to no one,
    /// and no side to itself.
    /// </summary>
    public bool AreHostile(Side side, Side other)
    {
        if (ReferenceEquals(side, other))
        {
            return false;
        }

        _work.ComparedSides();
        int row = IndexOf(side);
        int column = IndexOf(other);
        return row >= 0 && column >= 0 && _hostile[(row * Declared.Count) + column];
    }

    /// <summary>Whether any of <paramref name="sides"/> and any of <paramref name="others"/> are hostile to each other now.</summary>
    public bool AreAnyHostile(IReadOnlyList<Side> sides, IReadOnlyList<Side> others)
    {
        for (int i = 0; i < sides.Count; i++)
        {
            for (int j = 0; j < others.Count; j++)
            {
                if (AreHostile(sides[i], others[j]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The sides hostile to <paramref name="side"/> now, in declaration order.</summary>
    public IReadOnlyList<Side> HostileTo(Side side) => [.. Declared.Where(other => AreHostile(side, other))];

    /// <summary>
    /// How a move of <paramref name="points"/> toward <paramref name="side"/> moves a faction's dispositions: up toward
    /// the side and down toward every side hostile to it now (<see cref="Sides.Toward"/>), the reverse for less than 0,
    /// and nothing for neutral.
    /// </summary>
    public Dispositions Toward(Side side, int points)
    {
        foreach (var known in _moves)
        {
            if (known.Points == points && known.Side == side)
            {
                return known.Move;
            }
        }

        var move = _sides.Toward(side, points);
        _moves.Add((side, points, move));
        return move;
    }

    /// <summary>Every change of a faction's side so far, in the order they happened.</summary>
    public IReadOnlyList<SideChange> Changes => _changes;

    /// <summary>Every change of hostility between two sides so far, in the order they happened.</summary>
    public IReadOnlyList<HostilityChange> HostilityChanges => _hostilityChanges;

    /// <summary>
    /// Makes <paramref name="side"/> and <paramref name="other"/>, two different declared sides, hostile to each other if
    /// <paramref name="hostile"/>, or ends their hostility if not, from now on.
    /// </summary>
    /// <returns>The change this brought on <paramref name="tick"/>, or null if it already held.</returns>
    public HostilityChange? SetHostility(Side side, Side other, bool hostile, int tick)
    {
        if (AreHostile(side, other) == hostile)
        {
            return null;
        }

        _sides = _sides.WithHostility(side, other, hostile);
        _hostile = HostileAmong(_sides);
        _moves.Clear();
        var change = new HostilityChange(tick, side, other, hostile);
        _hostilityChanges.Add(change);
        return change;
    }

    /// <summary>The dispositions <paramref name="faction"/> has now toward each side, each from -100 to +100.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Dispositions DispositionsOf(string faction) => Of(faction).Dispositions;

    /// <summary>The side <paramref name="faction"/> is on now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Side SideOf(string faction) => Of(faction).Side;

    /// <summary>The side <paramref name="faction"/> started the run on (<see cref="Scenario.StartingSideOf"/>).</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Side StartingSideOf(string faction) => Of(faction).Started;

    /// <summary>The side <paramref name="army"/> fights for now: its faction's.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with the army's faction's id.</exception>
    public Side SideOf(Army army) => SideOf(army.Faction);

    /// <summary>Whether <paramref name="faction"/>'s disposition is fixed, so that nothing moves it.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public bool IsFixed(string faction) => Of(faction).Fixed;

    /// <summary>
    /// Moves <paramref name="faction"/>'s dispositions by <paramref name="move"/> (<see cref="Toward"/>, or several such
    /// moves added up), each staying from -100 to +100 once the whole move is made, and its side follows
    /// (<see cref="Sides.SideAfter"/>). A fixed faction's dispositions stay as they are.
    /// </summary>
    /// <returns>The change of side this brought on <paramref name="tick"/>, or null if the faction stays on its side.</returns>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public SideChange? Shift(string faction, Dispositions move, int tick)
    {
        // Left where its dispositions put it, a faction stays on its side too.
        var standing = Of(faction);
        if (standing.Fixed || !standing.Dispositions.AreMovedBy(move))
        {
            return null;
        }

        _work.WorkedOutDispositions();
        _work.WorkedOutSide();
        var dispositions = standing.Dispositions.Plus(move).Clamped();
        var side = _sides.SideAfter(standing.Side, dispositions);
        _factions[faction] = standing with { Dispositions = dispositions, Side = side };
        if (side == standing.Side)
        {
            return null;
        }

        var change = new SideChange(tick, faction, standing.Side, side);
        _changes.Add(change);
        return change;
    }

    private static bool[] HostileAmong(Sides sides)
    {
        int count = sides.Declared.Count;
        var hostile = new bool[count * count];
        for (int i = 0; i < hostile.Length; i++)
        {
            hostile[i] = sides.AreHostile(sides.Declared[i / count], sides.Declared[i % count]);
        }

        return hostile;
    }

    /// <summary>The index of <paramref name="side"/> among the declared sides, or -1 for neutral.</summary>
    private int IndexOf(Side side)
    {
        var declared = Declared;
        for (int i = 0; i < declared.Count; i++)
        {
            if (declared[i] == side)
            {
                return i;
            }
        }

        return -1;
    }

    private Standing Of(string faction) =>
        _factions.TryGetValue(faction, out var standing)
            ? standing
            : throw new KeyNotFoundException($"The scenario has no faction '{faction}'.");

    /// <param name="Started">The side it started the run on.</param>
    private sealed record Standing(Dispositions Dispositions, Side Side, bool Fixed, Side Started);
}
