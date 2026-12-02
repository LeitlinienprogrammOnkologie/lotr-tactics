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
/// (spec "Sides and hostility"). Every rule that read "the other side" asks it whether two sides are hostile, or which
/// sides are hostile to one, always in declaration order, so runs stay deterministic (ADR-0004).
/// </summary>
/// <remarks>
/// For now a scenario declares exactly two sides, hostile to each other (the loader checks it), so a faction's disposition
/// is still one number: its disposition toward the first side, whose negative is its disposition toward the second.
/// <see cref="SideAt"/>, <see cref="SideAfter"/> and <see cref="Toward"/> read that number.
/// </remarks>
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
        foreach (var pair in Hostility)
        {
            if (pair.Between(side, other))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The sides hostile to <paramref name="side"/>, in declaration order: none for neutral.</summary>
    public IReadOnlyList<Side> HostileTo(Side side) => [.. Declared.Where(other => AreHostile(side, other))];

    /// <summary>
    /// The side a faction or factionless character is on when their disposition toward the first side is
    /// <paramref name="disposition"/> and they had no side before it, as when a run starts: the first side at +60 or
    /// more, the second at -60 or less (+60 toward it), and neutral in between.
    /// </summary>
    public Side SideAt(int disposition) =>
        Declared.Count == 0 ? Side.Neutral
        : disposition >= Dispositions.JoinsSideAt ? Declared[0]
        : disposition <= -Dispositions.JoinsSideAt ? Declared[1]
        : Side.Neutral;

    /// <summary>
    /// The side a faction or factionless character on <paramref name="side"/> is on once their disposition toward the
    /// first side has moved to <paramref name="disposition"/>: the side it reaches +60 toward, or else the side they
    /// were on, unless their disposition toward it has come back inside +30, which is neutral.
    /// </summary>
    public Side SideAfter(Side side, int disposition) =>
        SideAt(disposition) is var reached && !reached.IsNeutral ? reached
        : !side.IsNeutral && side == Declared[0] && disposition >= Dispositions.FallsBackInside ? side
        : !side.IsNeutral && side == Declared[1] && disposition <= -Dispositions.FallsBackInside ? side
        : Side.Neutral;

    /// <summary>
    /// How far a move of <paramref name="points"/> toward <paramref name="side"/> moves a disposition toward the first
    /// side: a move toward a side raises the disposition toward it and lowers it toward every side hostile to it, so up
    /// for the first side, down for a side hostile to it, and not at all for neutral, which is no side.
    /// </summary>
    public int Toward(Side side, int points) =>
        Declared.Count == 0 || side.IsNeutral ? 0
        : side == Declared[0] ? points
        : AreHostile(side, Declared[0]) ? -points
        : 0;
}

/// <summary>
/// How far a faction or factionless character leans toward a side (design §5): from <see cref="Lowest"/> to
/// <see cref="Highest"/>. Reaching <see cref="JoinsSideAt"/> toward a side joins it, and only coming back inside
/// <see cref="FallsBackInside"/> returns to neutral. The gap between the two stops a side flip-flopping.
/// </summary>
public static class Dispositions
{
    public const int Lowest = -100;

    public const int Highest = 100;

    /// <summary>How far toward a side a disposition must reach to join it. A tuning value (design §16).</summary>
    public const int JoinsSideAt = 60;

    /// <summary>
    /// How far toward its side a disposition on a side must stay not to fall back to neutral. A tuning value (design §16).
    /// </summary>
    public const int FallsBackInside = 30;
}
