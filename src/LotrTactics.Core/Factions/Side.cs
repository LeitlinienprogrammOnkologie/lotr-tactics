
namespace LotrTactics.Core.Factions;

/// <summary>
/// One of the sides a scenario declares (design §5, ADR-0009), whose survival decides a run, or <see cref="Neutral"/>,
/// which is on no side. A side is plain data: <paramref name="Id"/> is how scenario data names it, and
/// <paramref name="Name"/> how reports print it.
/// </summary>
public sealed record Side(string Id, string Name)
{
    /// <summary>The word scenario data uses for being on no side, which no side may take as its id.</summary>
    public const string NeutralId = "neutral";

    /// <summary>On no side: hostile to no one, and no one is hostile to it.</summary>
    public static Side Neutral { get; } = new(NeutralId, NeutralId);

    /// <summary>Whether this is <see cref="Neutral"/>, on no side.</summary>
    public bool IsNeutral => this == Neutral;
}

/// <summary>Two declared sides at war with each other. Hostility is symmetric: the order of the two says nothing.</summary>
public sealed record HostilePair(Side First, Side Second)
{
    /// <summary>Whether the pair is <paramref name="side"/> and <paramref name="other"/>, in either order.</summary>
    public bool Between(Side side, Side other) =>
        (First == side && Second == other) || (First == other && Second == side);
}

/// <summary>
/// The sides a scenario declares, in declaration order, and the pairs of them that are hostile when a run starts
/// (spec "Sides and hostility"), or, in a run, as they stand now that anchors may have changed them
/// (<see cref="WithHostility"/>). Every rule that read "the other side" asks it whether two sides are hostile, or which
/// sides are hostile to one, always in declaration order, so runs stay deterministic (ADR-0004). It also holds the rules
/// that tie a faction's side to its dispositions (spec "Dispositions toward each side"): which side they put it on
/// (<see cref="SideAt"/>, <see cref="SideAfter"/>), and how a move toward a side moves them (<see cref="Toward"/>).
/// </summary>
public sealed record Sides(IReadOnlyList<Side> Declared, IReadOnlyList<HostilePair> Hostility)
{
    /// <summary>No sides at all, as a scenario not yet read has.</summary>
    public static Sides None { get; } = new([], []);

    /// <summary>The declared side with the id <paramref name="id"/>, or <see cref="Side.Neutral"/> for "neutral".</summary>
    /// <exception cref="KeyNotFoundException">The scenario declares no side with this id.</exception>
    public Side Named(string id) =>
        Find(id) ?? throw new KeyNotFoundException($"The scenario declares no side '{id}'.");

    /// <summary>The declared side with the id <paramref name="id"/>, <see cref="Side.Neutral"/> for "neutral", or null.</summary>
    public Side? Find(string id) =>
        string.Equals(id, Side.NeutralId, StringComparison.Ordinal) ? Side.Neutral
        : Declared.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.Ordinal));

    /// <summary>Whether <paramref name="side"/> and <paramref name="other"/> are hostile to each other. Neutral is hostile to no one.</summary>
    public bool AreHostile(Side side, Side other)
    {
        // By index, since this is asked more than anything else about sides, and an enumerator would be made each time.
        for (int i = 0; i < Hostility.Count; i++)
        {
            if (Hostility[i].Between(side, other))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The sides hostile to <paramref name="side"/>, in declaration order: none for neutral.</summary>
    public IReadOnlyList<Side> HostileTo(Side side) => [.. Declared.Where(other => AreHostile(side, other))];

    /// <summary>
    /// These sides with <paramref name="side"/> and <paramref name="other"/>, two different declared sides, made hostile
    /// to each other if <paramref name="hostile"/>, or at peace if not: as a run's hostility stands after an anchor
    /// changes it. Unchanged if that already holds.
    /// </summary>
    public Sides WithHostility(Side side, Side other, bool hostile) =>
        AreHostile(side, other) == hostile ? this
        : hostile ? this with { Hostility = [.. Hostility, new HostilePair(side, other)] }
        : this with { Hostility = [.. Hostility.Where(p => !p.Between(side, other))] };

    /// <summary>
    /// The side a faction or factionless character with <paramref name="dispositions"/> is on when they had no side
    /// before, as when a run starts: the side they favour most among those at +60 or more, ties going to the side declared
    /// first, and neutral if there is none.
    /// </summary>
    public Side SideAt(Dispositions dispositions) => SideAfter(Side.Neutral, dispositions);

    /// <summary>
    /// The side a faction or factionless character on <paramref name="side"/> is on once their dispositions have moved to
    /// <paramref name="dispositions"/>. On no side, they join the side they favour most at +60 or more (<see cref="SideAt"/>).
    /// On a side, they move to another only when their disposition toward that one has reached +60 and is higher than
    /// toward their own, to the highest such, ties going to the side declared first. Otherwise they stay on their side,
    /// unless their disposition toward it has come back inside +30, which is neutral.
    /// </summary>
    public Side SideAfter(Side side, Dispositions dispositions)
    {
        int own = dispositions.Toward(side);
        Side? best = null;
        int highest = 0;
        for (int i = 0; i < Declared.Count; i++)
        {
            var other = Declared[i];
            int toward = dispositions.Toward(other);
            if (other != side && toward >= Dispositions.JoinsSideAt && (side.IsNeutral || toward > own) && (best is null || toward > highest))
            {
                (best, highest) = (other, toward);
            }
        }

        return best ?? (!side.IsNeutral && own >= Dispositions.FallsBackInside ? side : Side.Neutral);
    }

    /// <summary>
    /// How a move of <paramref name="points"/> toward <paramref name="side"/> moves a faction's dispositions: up by that
    /// much toward the side, and down by as much toward every side hostile to it. A move of less than 0 is a move away
    /// from the side, the reverse. A move toward neutral, which is no side, moves nothing.
    /// </summary>
    public Dispositions Toward(Side side, int points)
    {
        if (side.IsNeutral)
        {
            return Dispositions.None;
        }

        var move = Dispositions.None.With(side, points);
        foreach (var hostile in HostileTo(side))
        {
            move = move.With(hostile, -points);
        }

        return move;
    }

    /// <summary>
    /// The dispositions a single number gives, which only a scenario with exactly two sides, hostile to each other, may
    /// write: <paramref name="disposition"/> toward the first side, and its negative toward the second.
    /// </summary>
    /// <exception cref="InvalidOperationException">The scenario does not have exactly two sides, hostile to each other.</exception>
    public Dispositions FromOneNumber(int disposition) =>
        HaveOneNumber
            ? Dispositions.None.With(Declared[0], disposition).With(Declared[1], -disposition)
            : throw new InvalidOperationException("Only a scenario with exactly two sides, hostile to each other, has a disposition of one number.");

    /// <summary>
    /// Whether a disposition can be written as one number: the scenario has exactly two sides, hostile to each other, so
    /// a disposition toward the first is always the negative of the one toward the second.
    /// </summary>
    public bool HaveOneNumber => Declared.Count == 2 && AreHostile(Declared[0], Declared[1]);
}

/// <summary>
/// How far a faction or factionless character leans toward each side (design §5), from <see cref="Lowest"/> to
/// <see cref="Highest"/>, 0 toward a side not given. Reaching <see cref="JoinsSideAt"/> toward a side joins it, and only
/// coming back inside <see cref="FallsBackInside"/> returns to neutral. The gap between the two stops a side flip-flopping
/// (<see cref="Sides.SideAfter"/>). The same shape also says how far a move shifts each disposition
/// (<see cref="Sides.Toward"/>), which <see cref="Plus"/> adds. Two are equal when they lean the same way toward every side.
/// </summary>
public sealed class Dispositions : IEquatable<Dispositions>
{
    public const int Lowest = -100;

    public const int Highest = 100;

    /// <summary>How far toward a side a disposition must reach to join it. A tuning value (design §16).</summary>
    public const int JoinsSideAt = 60;

    /// <summary>
    /// How far toward its side a disposition on a side must stay not to fall back to neutral. A tuning value (design §16).
    /// </summary>
    public const int FallsBackInside = 30;

    /// <summary>The disposition toward each side it isn't 0 toward, by the side's id in ordinal order. There are only ever a few.</summary>
    private readonly (string Side, int Toward)[] _bySide;

    private Dispositions((string Side, int Toward)[] bySide) => _bySide = bySide;

    /// <summary>A disposition of 0 toward every side, or a move that moves nothing.</summary>
    public static Dispositions None { get; } = new([]);

    /// <summary>Whether every disposition is 0.</summary>
    public bool IsNone => _bySide.Length == 0;

    /// <summary>The disposition toward <paramref name="side"/>: 0 for one not given, and for neutral, which is no side.</summary>
    public int Toward(Side side) => Toward(side.Id);

    /// <summary>These dispositions with the one toward <paramref name="side"/> set to <paramref name="disposition"/>.</summary>
    public Dispositions With(Side side, int disposition) => With(side.Id, disposition);

    /// <summary>Whether <paramref name="move"/> would move any of these dispositions, each staying within its limits.</summary>
    public bool AreMovedBy(Dispositions move)
    {
        foreach (var (side, by) in move._bySide)
        {
            int toward = Toward(side);
            if (Math.Clamp(toward + by, Lowest, Highest) != toward)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>These dispositions moved by <paramref name="move"/>, side by side, with no limit: see <see cref="Clamped"/>.</summary>
    public Dispositions Plus(Dispositions move)
    {
        // Both are in the order of the sides' ids.
        var sum = new (string Side, int Toward)[_bySide.Length + move._bySide.Length];
        int count = 0;
        int i = 0;
        int j = 0;
        while (i < _bySide.Length || j < move._bySide.Length)
        {
            int order = i == _bySide.Length ? 1
                : j == move._bySide.Length ? -1
                : string.CompareOrdinal(_bySide[i].Side, move._bySide[j].Side);
            var (side, toward) = order > 0 ? (move._bySide[j].Side, 0) : _bySide[i++];
            toward += order >= 0 ? move._bySide[j++].Toward : 0;
            if (toward != 0)
            {
                sum[count++] = (side, toward);
            }
        }

        return new(count == sum.Length ? sum : sum[..count]);
    }

    /// <summary>These dispositions, each kept from <see cref="Lowest"/> to <see cref="Highest"/>.</summary>
    public Dispositions Clamped() =>
        Array.Exists(_bySide, d => d.Toward is < Lowest or > Highest)
            ? new(Array.ConvertAll(_bySide, d => (d.Side, Math.Clamp(d.Toward, Lowest, Highest))))
            : this;

    public bool Equals(Dispositions? other) => other is not null && _bySide.SequenceEqual(other._bySide);

    public override bool Equals(object? obj) => Equals(obj as Dispositions);

    public override int GetHashCode() => _bySide.Length;

    public override string ToString() => $"{{ {string.Join(", ", _bySide.Select(d => $"{d.Side}: {d.Toward}"))} }}";

    private int Toward(string side)
    {
        foreach (var (id, toward) in _bySide)
        {
            if (string.Equals(id, side, StringComparison.Ordinal))
            {
                return toward;
            }
        }

        return 0;
    }

    private Dispositions With(string side, int disposition)
    {
        List<(string Side, int Toward)> bySide = [.. _bySide.Where(d => !string.Equals(d.Side, side, StringComparison.Ordinal))];
        if (disposition != 0)
        {
            int after = bySide.FindIndex(d => string.CompareOrdinal(d.Side, side) > 0);
            bySide.Insert(after >= 0 ? after : bySide.Count, (side, disposition));
        }

        return new([.. bySide]);
    }
}
