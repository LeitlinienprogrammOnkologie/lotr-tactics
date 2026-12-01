using System.Numerics;

namespace LotrTactics.Core.Numerics;

/// <summary>
/// An unevaluated sum of two doubles, <see cref="Hi"/> + <see cref="Lo"/>, that carries about 106 bits (Dekker 1971;
/// Hida, Li and Bailey, "Library for double-double and quad-double arithmetic", 2007). It is built only from IEEE 754
/// addition, subtraction, multiplication and division of doubles, which are exactly rounded, so it gives the same
/// result on every platform as long as nothing fuses or reorders them, which .NET never does.
/// </summary>
internal readonly struct DoubleDouble : IAdditionOperators<DoubleDouble, DoubleDouble, DoubleDouble>, IMultiplyOperators<DoubleDouble, DoubleDouble, DoubleDouble>
{
    /// <summary>2^27 + 1, which splits a double into two halves of 26 bits.</summary>
    private const double Splitter = 134217729.0;

    public DoubleDouble(double hi, double lo = 0)
    {
        Hi = hi;
        Lo = lo;
    }

    /// <summary>The leading part, which is the sum rounded to a double.</summary>
    public double Hi { get; }

    /// <summary>The trailing part, no more than half an ulp of <see cref="Hi"/>.</summary>
    public double Lo { get; }

    public static implicit operator DoubleDouble(double value) => new(value);

    public static DoubleDouble operator -(DoubleDouble a) => new(-a.Hi, -a.Lo);

    public static DoubleDouble operator +(DoubleDouble a, DoubleDouble b)
    {
        var (s, e) = TwoSum(a.Hi, b.Hi);
        var (t, f) = TwoSum(a.Lo, b.Lo);
        (s, e) = QuickTwoSum(s, e + t);
        return Normalised(s, e + f);
    }

    public static DoubleDouble operator -(DoubleDouble a, DoubleDouble b) => a + (-b);

    public static DoubleDouble operator *(DoubleDouble a, DoubleDouble b)
    {
        var (p, e) = TwoProduct(a.Hi, b.Hi);
        return Normalised(p, e + ((a.Hi * b.Lo) + (a.Lo * b.Hi)));
    }

    public static DoubleDouble operator /(DoubleDouble a, DoubleDouble b)
    {
        double q1 = a.Hi / b.Hi;
        var r = a - (b * q1);
        double q2 = r.Hi / b.Hi;
        r -= b * q2;
        double q3 = r.Hi / b.Hi;
        return Normalised(q1, q2) + q3;
    }

    /// <summary>The exact sum of two doubles: the rounded sum and its rounding error (Knuth).</summary>
    public static (double Sum, double Error) TwoSum(double a, double b)
    {
        double s = a + b;
        double v = s - a;
        return (s, (a - (s - v)) + (b - v));
    }

    /// <summary>The exact product of two doubles: the rounded product and its rounding error (Dekker).</summary>
    public static (double Product, double Error) TwoProduct(double a, double b)
    {
        double p = a * b;
        var (ah, al) = Halves(a);
        var (bh, bl) = Halves(b);
        return (p, ((((ah * bh) - p) + (ah * bl)) + (al * bh)) + (al * bl));
    }

    /// <summary>The exact product of two doubles as a double-double.</summary>
    public static DoubleDouble Product(double a, double b)
    {
        var (p, e) = TwoProduct(a, b);
        return Normalised(p, e);
    }

    /// <summary>The sum of two doubles as a double-double; <paramref name="hi"/> must be no smaller than <paramref name="lo"/>.</summary>
    private static DoubleDouble Normalised(double hi, double lo)
    {
        var (s, e) = QuickTwoSum(hi, lo);
        return new DoubleDouble(s, e);
    }

    private static (double Sum, double Error) QuickTwoSum(double a, double b)
    {
        double s = a + b;
        return (s, b - (s - a));
    }

    /// <summary>Splits a double into a high and a low half whose products with another half are exact (Veltkamp).</summary>
    private static (double High, double Low) Halves(double a)
    {
        double t = Splitter * a;
        double high = t - (t - a);
        return (high, a - high);
    }
}
