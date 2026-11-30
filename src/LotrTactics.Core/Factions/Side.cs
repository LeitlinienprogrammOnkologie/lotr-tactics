namespace LotrTactics.Core.Factions;

/// <summary>The allegiances whose survival decides a run (design §5, §10), and neither.</summary>
public enum Side
{
    /// <summary>On neither side.</summary>
    Neutral,

    Good,

    Evil,
}

/// <summary>
/// How far a faction or factionless character leans towards good or evil (design §5): from <see cref="Lowest"/> (evil)
/// to <see cref="Highest"/> (good). Crossing <see cref="JoinsSideAt"/> either way joins that side.
/// </summary>
/// <remarks>
/// Dispositions are fixed in milestone 1, so a side follows from the disposition alone. Once swaying moves them, a
/// disposition falling back inside ±30 returns to neutral; that gap needs the side a disposition had before, and comes
/// with swaying.
/// </remarks>
public static class Dispositions
{
    public const int Lowest = -100;

    public const int Highest = 100;

    /// <summary>How far from 0 a disposition must reach to join a side. A tuning value (design §16).</summary>
    public const int JoinsSideAt = 60;

    /// <summary>The side <paramref name="disposition"/> puts a faction or factionless character on.</summary>
    public static Side SideOf(int disposition) =>
        disposition >= JoinsSideAt ? Side.Good
        : disposition <= -JoinsSideAt ? Side.Evil
        : Side.Neutral;

    /// <summary>The other side: good for evil and evil for good. Neutral has no other side.</summary>
    public static Side Opposite(this Side side) =>
        side switch
        {
            Side.Good => Side.Evil,
            Side.Evil => Side.Good,
            _ => Side.Neutral,
        };

    /// <summary>Whether <paramref name="side"/> and <paramref name="other"/> are the good side and the evil side.</summary>
    public static bool Opposes(this Side side, Side other) => side != Side.Neutral && other == side.Opposite();
}
