namespace LotrTactics.Core.Characters;

/// <summary>A character's measures of inner strength, which drain and recover (design §5).</summary>
public enum Pool
{
    /// <summary>Resists corruption. Spent, it leaves the character corrupted.</summary>
    Will,

    /// <summary>Resists despair. It responds to what the character's faction believes, not to the truth.</summary>
    Hope,
}

/// <summary>
/// How much of each pool a character has (design §5), each from <see cref="Lowest"/>, spent, to <see cref="Highest"/>.
/// Plain data, so a run's pools can be written out (ADR-0004).
/// </summary>
public sealed record Pools(double Will, double Hope)
{
    /// <summary>A pool at this is spent.</summary>
    public const double Lowest = 0;

    public const double Highest = 100;

    /// <summary>Every pool at <see cref="Highest"/>: what a character starts with where scenario data gives none.</summary>
    public static Pools Full { get; } = new(Highest, Highest);

    /// <summary>How much of <paramref name="pool"/> there is.</summary>
    public double Of(Pool pool) =>
        pool switch
        {
            Pool.Will => Will,
            Pool.Hope => Hope,
            _ => throw new ArgumentOutOfRangeException(nameof(pool), pool, "There is no such pool."),
        };

    /// <summary>
    /// These pools with <paramref name="pool"/> moved by <paramref name="by"/>, up if it is more than 0 and down if less,
    /// and kept from <see cref="Lowest"/> to <see cref="Highest"/>.
    /// </summary>
    public Pools Adjust(Pool pool, double by)
    {
        double value = Math.Clamp(Of(pool) + by, Lowest, Highest);
        return pool switch
        {
            Pool.Will => this with { Will = value },
            Pool.Hope => this with { Hope = value },
            _ => throw new ArgumentOutOfRangeException(nameof(pool), pool, "There is no such pool."),
        };
    }

    /// <summary>Whether <paramref name="pool"/> is spent: down to <see cref="Lowest"/>.</summary>
    public bool IsSpent(Pool pool) => Of(pool) <= Lowest;
}
