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
/// to <see cref="Highest"/> (good). Reaching <see cref="JoinsSideAt"/> either way joins that side, and only coming back
/// inside <see cref="FallsBackInside"/> returns to neutral. The gap between the two stops a side flip-flopping.
/// </summary>
public static class Dispositions
{
    public const int Lowest = -100;

    public const int Highest = 100;

    /// <summary>How far from 0 a disposition must reach to join a side. A tuning value (design §16).</summary>
    public const int JoinsSideAt = 60;

    /// <summary>
    /// How close to 0 a disposition on a side must come to fall back to neutral: below +30 for the good side, above -30
    /// for the evil side. A tuning value (design §16).
    /// </summary>
    public const int FallsBackInside = 30;

    /// <summary>
    /// The side <paramref name="disposition"/> puts a faction or factionless character on when they have no side before
    /// it, as when a run starts.
    /// </summary>
    public static Side SideOf(int disposition) =>
        disposition >= JoinsSideAt ? Side.Good
        : disposition <= -JoinsSideAt ? Side.Evil
        : Side.Neutral;

    /// <summary>
    /// The side a faction or factionless character on <paramref name="side"/> is on once their disposition has moved to
    /// <paramref name="disposition"/>: the side it reaches at ±60, or else the side they were on, unless it has come back
    /// inside ±30, which is neutral.
    /// </summary>
    public static Side SideAfter(Side side, int disposition) =>
        SideOf(disposition) is var reached and not Side.Neutral ? reached
        : side == Side.Good && disposition >= FallsBackInside ? Side.Good
        : side == Side.Evil && disposition <= -FallsBackInside ? Side.Evil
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

    /// <summary>
    /// A move of <paramref name="points"/> disposition points toward <paramref name="side"/>: up for good, down for evil,
    /// and none for neutral, which is no side.
    /// </summary>
    public static int Signed(this Side side, int points) =>
        side switch
        {
            Side.Good => points,
            Side.Evil => -points,
            _ => 0,
        };
}
