using LotrTactics.Core.Randomness;

namespace LotrTactics.Core.Contests;

/// <summary>
/// An opposed test of one rating against another, settled by chance (design §9). The chance of success is a logistic
/// curve of the rating difference plus modifiers: even ratings give one chance in two, and each point of difference
/// multiplies the odds by e^<see cref="Steepness"/>.
/// </summary>
public static class Contest
{
    /// <summary>How sharply the chance rises with the rating difference. A tuning value (design §16).</summary>
    public const double Steepness = 0.5;

    /// <summary>The chance that <paramref name="rating"/> beats <paramref name="opposing"/>, from 0 to 1.</summary>
    /// <param name="modifiers">Rating points added to the difference, such as a bonus for terrain or a worn item.</param>
    public static double Chance(int rating, int opposing, double modifiers = 0) =>
        1 / (1 + Math.Exp(-Steepness * (rating - opposing + modifiers)));

    /// <summary>
    /// Settles a contest with the draw at <paramref name="key"/>: it succeeds when that draw falls under its
    /// <see cref="Chance"/>. Each contest needs a key of its own, such as one per contestant, opponent and tick.
    /// </summary>
    public static bool Succeeds(KeyedRandom random, in DrawKey key, int rating, int opposing, double modifiers = 0)
    {
        ArgumentNullException.ThrowIfNull(random);
        return random.Uniform(key) < Chance(rating, opposing, modifiers);
    }
}
