using System.Numerics;

namespace LotrTactics.Core.Numerics;

/// <summary>
/// The core's own exponential, logarithm and cosine (ADR-0004, amendment of December 2026). The runtime's maths library
/// may differ in the last bit between native .NET and WebAssembly, and a draw compared against a chance that differs
/// in the last bit can flip, so the core computes these itself, in plain double arithmetic and integer arithmetic.
/// Each works in <see cref="DoubleDouble"/> precision and rounds once at the end, so its result is the exactly rounded
/// one but for the rarest of inputs, and within 1 ulp of the runtime's everywhere. The only calls into
/// <see cref="Math"/> are exactly rounded ones: <see cref="Math.Round(double)"/>, <see cref="Math.Abs(double)"/> and
/// <see cref="Math.ScaleB"/>.
/// </summary>
public static class Maths
{
    /// <summary>Above this, e^x overflows: ln(<see cref="double.MaxValue"/>) is 709.78.</summary>
    private const double ExpOverflow = 709.8;

    /// <summary>Below this, e^x rounds to 0: ln(2^−1075) is −745.13.</summary>
    private const double ExpUnderflow = -745.2;

    private const double SixtyFourOverLn2 = 92.33248261689366;

    private const double TwoOverPi = 0.6366197723675814;

    private const double SquareRootOfTwo = 1.4142135623730951;

    private const double SmallestNormal = 2.2250738585072014E-308;

    /// <summary>The 52 bits of a double that hold its significand without the leading 1.</summary>
    private const long SignificandBits = 0x000F_FFFF_FFFF_FFFFL;

    /// <summary>From here on, a cosine's argument is reduced with 2/π to 1,600 bits rather than with π/2 to four doubles.</summary>
    private const double LargeArgument = 1048576.0;

    /// <summary>Terms of a series smaller than this, relative to a sum near 1, no longer change a double-double.</summary>
    private const double Negligible = 1e-34;

    private static readonly DoubleDouble Ln2 = new(ExactConstants.Ln2[0], ExactConstants.Ln2[1]);

    private static readonly DoubleDouble HalfPi = new(ExactConstants.HalfPi[0], ExactConstants.HalfPi[1]);

    /// <summary>ln 2 / 64 as three doubles: the step of the exponential's reduction.</summary>
    private static readonly double[] Ln2Over64 = [.. ExactConstants.Ln2.Select(part => part / 64)];

    /// <summary>2^(j/64) for j from 0 to 63.</summary>
    private static readonly DoubleDouble[] TwoToTheSixtyFourths = [.. Enumerable.Range(0, 64).Select(j => ExpSeries(Ln2 * j / 64))];

    /// <summary>1/5!, 1/4!, …, 1/1!, 1/0!: the exponential's Taylor series to r⁵, highest first.</summary>
    private static readonly DoubleDouble[] ExpTerms = [.. Enumerable.Range(0, 6).Reverse().Select(k => 1 / Factorial(k))];

    /// <summary>1/11!, …, 1/6!: the rest of the series, which needs only double precision for |r| ≤ ln 2/128.</summary>
    private static readonly double[] ExpTail = [.. Enumerable.Range(6, 6).Reverse().Select(k => (1 / Factorial(k)).Hi)];

    /// <summary>For the 92 table points c = 1 + i/128 that cover √½ to √2: 1/c rounded to a double.</summary>
    private static readonly double[] Reciprocals = [.. Enumerable.Range(-38, 92).Select(i => 1 / (1 + (i / 128.0)))];

    /// <summary>−ln of each of <see cref="Reciprocals"/>.</summary>
    private static readonly DoubleDouble[] LogsOfReciprocals = [.. Reciprocals.Select(c => -Log1pSeries(new DoubleDouble(c) - 1))];

    /// <summary>1/7, −1/6, …, 1: ln(1 + t)/t's Taylor series to t⁶, highest first.</summary>
    private static readonly DoubleDouble[] Log1pTerms = [.. Enumerable.Range(1, 7).Reverse().Select(k => (k % 2 == 1 ? 1 : -1) / (DoubleDouble)k)];

    /// <summary>1/14, −1/13, …, −1/8: the rest of the series, which needs only double precision for |t| ≤ 1/180.</summary>
    private static readonly double[] Log1pTail = [.. Enumerable.Range(8, 7).Reverse().Select(k => (k % 2 == 1 ? 1.0 : -1.0) / k)];

    /// <summary>(−1)^k/(2k)! for k from 8 down to 0: the cosine's Taylor series in r², highest first.</summary>
    private static readonly DoubleDouble[] CosTerms = [.. Enumerable.Range(0, 9).Reverse().Select(k => Signed(k, 1 / Factorial(2 * k)))];

    /// <summary>(−1)^k/(2k)! for k from 14 down to 9, which need only double precision for |r| ≤ π/4.</summary>
    private static readonly double[] CosTail = [.. Enumerable.Range(9, 6).Reverse().Select(k => Signed(k, 1 / Factorial(2 * k)).Hi)];

    /// <summary>(−1)^k/(2k + 1)! for k from 8 down to 0: the sine's Taylor series divided by r, in r², highest first.</summary>
    private static readonly DoubleDouble[] SinTerms = [.. Enumerable.Range(0, 9).Reverse().Select(k => Signed(k, 1 / Factorial((2 * k) + 1)))];

    /// <summary>(−1)^k/(2k + 1)! for k from 14 down to 9.</summary>
    private static readonly double[] SinTail = [.. Enumerable.Range(9, 6).Reverse().Select(k => Signed(k, 1 / Factorial((2 * k) + 1)).Hi)];

    /// <summary>
    /// e^<paramref name="x"/>. The argument is reduced to x = (64m + j)·ln 2/64 + r with |r| ≤ ln 2/128, so that
    /// e^x = 2^m · 2^(j/64) · e^r, and e^r is summed by its Taylor series. A result below 2^−1022 is rounded twice,
    /// to 53 bits and then to the subnormal's fewer, so it can be 1 ulp off; no run comes near one.
    /// </summary>
    public static double Exp(double x)
    {
        if (double.IsNaN(x))
        {
            return x;
        }

        if (x > ExpOverflow)
        {
            return double.PositiveInfinity;
        }

        if (x < ExpUnderflow)
        {
            return 0;
        }

        double n = Math.Round(x * SixtyFourOverLn2);
        var r = Remainder(x, n, Ln2Over64);

        double rest = Power(r.Hi, 6) * Horner(r.Hi, ExpTail);
        var expR = Horner(r, ExpTerms) + rest;

        int steps = (int)n;
        var result = TwoToTheSixtyFourths[steps & 63] * expR;
        return Math.ScaleB(result.Hi, steps >> 6);
    }

    /// <summary>
    /// The natural logarithm of <paramref name="x"/>. With x = 2^e·m and √½ ≤ m &lt; √2, and c the nearest of 92 table
    /// points to m: ln x = e·ln 2 − ln(1/c) + ln(1 + t), where t = m·(1/c) − 1 is exact and |t| ≤ 1/180.
    /// </summary>
    public static double Log(double x)
    {
        if (double.IsNaN(x) || x < 0)
        {
            return double.NaN;
        }

        if (x == 0)
        {
            return double.NegativeInfinity;
        }

        if (double.IsPositiveInfinity(x))
        {
            return x;
        }

        int exponent = 0;
        if (x < SmallestNormal)
        {
            x = Math.ScaleB(x, 54);
            exponent = -54;
        }

        long bits = BitConverter.DoubleToInt64Bits(x);
        exponent += (int)(bits >> 52) - 1023;
        double m = BitConverter.Int64BitsToDouble((bits & SignificandBits) | 0x3FF0_0000_0000_0000L);
        if (m > SquareRootOfTwo)
        {
            m /= 2;
            exponent++;
        }

        int i = (int)Math.Round((m - 1) * 128) + 38;
        var (p, e) = DoubleDouble.TwoProduct(m, Reciprocals[i]);
        var t = new DoubleDouble(p - 1) + e;

        double rest = Power(t.Hi, 7) * Horner(t.Hi, Log1pTail);
        var log1p = t * (Horner(t, Log1pTerms) + rest);

        return ((Ln2 * exponent) + LogsOfReciprocals[i] + log1p).Hi;
    }

    /// <summary>
    /// The cosine of <paramref name="x"/>, in radians. The argument is reduced to x = n·π/2 + r with |r| ≤ π/4, and the
    /// sine or cosine of r, by quadrant, is summed by its Taylor series. Arguments of a million and more are reduced
    /// exactly, in integer arithmetic, by Payne and Hanek's method.
    /// </summary>
    public static double Cos(double x)
    {
        if (!double.IsFinite(x))
        {
            return double.NaN;
        }

        x = Math.Abs(x);
        var (quadrant, r) = x < LargeArgument ? Reduce(x) : ReduceLarge(x);
        var result = quadrant switch
        {
            0 => CosOfReduced(r),
            1 => -SinOfReduced(r),
            2 => -CosOfReduced(r),
            _ => SinOfReduced(r),
        };

        return result.Hi;
    }

    /// <summary>x − n·π/2 for the nearest n, with π/2 in four doubles.</summary>
    private static (int Quadrant, DoubleDouble R) Reduce(double x)
    {
        double n = Math.Round(x * TwoOverPi);
        return ((int)((long)n & 3), Remainder(x, n, ExactConstants.HalfPi));
    }

    /// <summary>
    /// x − n·c in double-double precision, with the constant c given as the sum of <paramref name="parts"/>, largest
    /// first (Cody and Waite). The first part's product and its difference from x are exact; the middle parts'
    /// products are carried in double-double, and the last, smallest part's in a double.
    /// </summary>
    private static DoubleDouble Remainder(double x, double n, double[] parts)
    {
        var (p, e) = DoubleDouble.TwoProduct(n, parts[0]);
        var (s, g) = DoubleDouble.TwoSum(x, -p);
        var r = new DoubleDouble(s, g) - e;
        for (int i = 1; i < parts.Length - 1; i++)
        {
            r -= DoubleDouble.Product(n, parts[i]);
        }

        return r - (n * parts[^1]);
    }

    /// <summary>x − n·π/2 for the nearest n, from x·2/π worked out exactly in integers (Payne and Hanek).</summary>
    private static (int Quadrant, DoubleDouble R) ReduceLarge(double x)
    {
        long bits = BitConverter.DoubleToInt64Bits(x);
        int exponent = (int)(bits >> 52) - 1075;
        var significand = new BigInteger((bits & SignificandBits) | (1L << 52));

        // x·2/π = significand·TwoOverPi / 2^shift: split it into the nearest whole number and a fraction of at most ½.
        int shift = ExactConstants.FractionBits - exponent;
        var product = significand * ExactConstants.TwoOverPi;
        var whole = product >> shift;
        var fraction = product - (whole << shift);
        if (fraction >= BigInteger.One << (shift - 1))
        {
            fraction -= BigInteger.One << shift;
            whole += 1;
        }

        double[] f = ExactConstants.Doubles(fraction, shift, 2);
        return ((int)(whole & 3), new DoubleDouble(f[0], f[1]) * HalfPi);
    }

    private static DoubleDouble CosOfReduced(DoubleDouble r)
    {
        var r2 = r * r;
        double rest = Power(r2.Hi, 9) * Horner(r2.Hi, CosTail);
        return Horner(r2, CosTerms) + rest;
    }

    private static DoubleDouble SinOfReduced(DoubleDouble r)
    {
        var r2 = r * r;
        double rest = Power(r2.Hi, 9) * Horner(r2.Hi, SinTail);
        return r * (Horner(r2, SinTerms) + rest);
    }

    /// <summary>e^<paramref name="r"/> by its Taylor series, summed until its terms no longer count; for the table.</summary>
    private static DoubleDouble ExpSeries(DoubleDouble r)
    {
        DoubleDouble sum = 1;
        DoubleDouble term = 1;
        for (int k = 1; Math.Abs(term.Hi) > Negligible; k++)
        {
            term = term * r / k;
            sum += term;
        }

        return sum;
    }

    /// <summary>ln(1 + t) = 2·atanh(t/(2 + t)), by atanh's series until its terms no longer count; for the table.</summary>
    private static DoubleDouble Log1pSeries(DoubleDouble t)
    {
        var s = t / (2 + t);
        var s2 = s * s;
        DoubleDouble sum = 0;
        var power = s;
        for (int k = 1; Math.Abs(power.Hi) > Negligible * Math.Abs(s.Hi); k += 2)
        {
            sum += power / k;
            power *= s2;
        }

        return sum * 2;
    }

    private static DoubleDouble Factorial(int k)
    {
        DoubleDouble product = 1;
        for (int i = 2; i <= k; i++)
        {
            product *= i;
        }

        return product;
    }

    /// <summary><paramref name="x"/> to a small whole <paramref name="power"/>, by repeated multiplication.</summary>
    private static double Power(double x, int power)
    {
        double product = x;
        for (int i = 1; i < power; i++)
        {
            product *= x;
        }

        return product;
    }

    private static DoubleDouble Signed(int k, DoubleDouble value) => k % 2 == 0 ? value : -value;

    /// <summary>The polynomial with <paramref name="coefficients"/>, highest power first, at <paramref name="x"/>.</summary>
    private static T Horner<T>(T x, T[] coefficients)
        where T : IAdditionOperators<T, T, T>, IMultiplyOperators<T, T, T>
    {
        var sum = coefficients[0];
        for (int i = 1; i < coefficients.Length; i++)
        {
            sum = (sum * x) + coefficients[i];
        }

        return sum;
    }
}
