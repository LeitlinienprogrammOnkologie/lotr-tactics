using LotrTactics.Core.Numerics;
using LotrTactics.Core.Randomness;

namespace LotrTactics.Core.Contests;

/// <summary>
/// How a contest, an opposed test of one rating against another, is settled by chance (design §9). The chance of
/// success is a logistic curve of the rating difference plus modifiers: even ratings give one chance in two, and each
/// point of difference multiplies the odds by e^<paramref name="Steepness"/>. The steepness is a tuning value in scenario
/// data (design §16).
/// </summary>
/// <param name="Steepness">How sharply the chance rises with the rating difference. More than 0.</param>
public sealed record ContestCurve(double Steepness)
{
    /// <summary>The curve of a scenario that sets none: a steepness of 0.5.</summary>
    public static ContestCurve Default { get; } = new(0.5);

    /// <summary>The chance that <paramref name="rating"/> beats <paramref name="opposing"/>, from 0 to 1.</summary>
    /// <param name="modifiers">Rating points added to the difference, such as a bonus for terrain or a worn item.</param>
    public double Chance(int rating, int opposing, double modifiers = 0) => ChanceAt(rating - opposing + modifiers);

    /// <summary>The chance with <paramref name="difference"/> between the ratings, modifiers among them.</summary>
    internal double ChanceAt(double difference) => 1 / (1 + Maths.Exp(-Steepness * difference));

    /// <summary>
    /// Settles a contest with the draw at <paramref name="key"/>: it succeeds when that draw falls under its
    /// <see cref="Chance"/>. Each contest needs a key of its own, such as one per contestant, opponent and tick.
    /// </summary>
    public bool Succeeds(KeyedRandom random, in DrawKey key, int rating, int opposing, double modifiers = 0)
    {
        ArgumentNullException.ThrowIfNull(random);
        return random.Uniform(key) < random.ChanceAt(rating - opposing + modifiers, this);
    }
}
