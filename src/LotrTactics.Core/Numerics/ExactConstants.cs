using System.Numerics;

namespace LotrTactics.Core.Numerics;

/// <summary>
/// The constants <see cref="Maths"/> reduces its arguments by, worked out once in integer arithmetic so that none is
/// copied in by hand: ln 2 from the series Σ 1/(k·2^k), and π from Machin's formula, 16·atan(1/5) − 4·atan(1/239).
/// Each is held as a fixed-point integer with <see cref="FractionBits"/> bits after the point and cut into doubles
/// whose sum is the constant to far more bits than a double-double needs.
/// </summary>
internal static class ExactConstants
{
    /// <summary>Bits after the point of the fixed-point integers; also how many bits of 2/π are kept.</summary>
    public const int FractionBits = 1600;

    /// <summary>Extra bits carried while summing a series, so that its truncation errors fall below the kept bits.</summary>
    private const int GuardBits = 64;

    private static readonly BigInteger Pi = (16 * Arctangent(5) - 4 * Arctangent(239)) >> GuardBits;

    /// <summary>ln 2 as three doubles, largest first.</summary>
    public static double[] Ln2 { get; } = Doubles(NaturalLogOfTwo(), FractionBits, 3);

    /// <summary>π/2 as four doubles, largest first.</summary>
    public static double[] HalfPi { get; } = Doubles(Pi, FractionBits + 1, 4);

    /// <summary>2/π · 2^<see cref="FractionBits"/>, rounded down: Payne and Hanek's table for reducing large arguments.</summary>
    public static BigInteger TwoOverPi { get; } = (BigInteger.One << ((2 * FractionBits) + 1)) / Pi;

    /// <summary>
    /// <paramref name="value"/> · 2^−<paramref name="fractionBits"/> as <paramref name="count"/> doubles of 53 bits each,
    /// largest first, each the rounded remainder of the ones before; zeros when the value runs out.
    /// </summary>
    public static double[] Doubles(BigInteger value, int fractionBits, int count)
    {
        var parts = new double[count];
        for (int i = 0; i < count && !value.IsZero; i++)
        {
            int shift = Math.Max(0, (int)BigInteger.Abs(value).GetBitLength() - 53);
            var head = shift == 0 ? value : (value + (BigInteger.One << (shift - 1))) >> shift;
            parts[i] = Math.ScaleB((long)head, shift - fractionBits);
            value -= head << shift;
        }

        return parts;
    }

    /// <summary>atan(1/<paramref name="inverse"/>) as a fixed-point integer with guard bits, by its Taylor series.</summary>
    private static BigInteger Arctangent(int inverse)
    {
        var power = (BigInteger.One << (FractionBits + GuardBits)) / inverse;
        var sum = BigInteger.Zero;
        for (int k = 0; !power.IsZero; k++)
        {
            var term = power / ((2 * k) + 1);
            sum += k % 2 == 0 ? term : -term;
            power /= inverse * inverse;
        }

        return sum;
    }

    /// <summary>ln 2 = Σ 1/(k·2^k) as a fixed-point integer.</summary>
    private static BigInteger NaturalLogOfTwo()
    {
        var one = BigInteger.One << (FractionBits + GuardBits);
        var sum = BigInteger.Zero;
        for (int k = 1; k <= FractionBits + GuardBits; k++)
        {
            sum += (one >> k) / k;
        }

        return sum >> GuardBits;
    }
}
