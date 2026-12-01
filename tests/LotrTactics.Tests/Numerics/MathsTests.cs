using LotrTactics.Core.Numerics;

// Math.Exp, Math.Log and Math.Cos are banned (RS0030) because they may differ in the last bit between native .NET and
// WebAssembly. Here they are only the oracle that the core's own functions are checked against.
#pragma warning disable RS0030

namespace LotrTactics.Tests.Numerics;

/// <summary>
/// The core's own exponential, logarithm and cosine (ADR-0004, amendment of December 2026): plain double arithmetic,
/// so a run gives the same result natively and in WebAssembly. Each is checked against the runtime's maths library,
/// on a dense grid over the ranges the core uses and on the edges, to within 1 ulp.
/// </summary>
public class MathsTests
{
    [Fact]
    public void ExpIsWithinOneUlpOfTheRuntimesOnADenseGrid()
    {
        // Contest curves take e to minus the steepness times a rating difference: tens at most, either way.
        AssertWithinOneUlp(Math.Exp, Maths.Exp, Grid(-50, 50, 1_000_001));
        AssertWithinOneUlp(Math.Exp, Maths.Exp, Grid(-745, 709.78, 200_001));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-1.0)]
    [InlineData(double.Epsilon)]
    [InlineData(-double.Epsilon)]
    [InlineData(1e-300)]
    [InlineData(709.782712893384)]
    [InlineData(709.7827128933841)]
    [InlineData(-708.3964185322641)]
    [InlineData(-708.4)]
    [InlineData(-740.0)]
    [InlineData(-745.1332191019411)]
    [InlineData(-745.1332191019412)]
    [InlineData(-746.0)]
    [InlineData(1000.0)]
    [InlineData(-1000.0)]
    [InlineData(double.MaxValue)]
    [InlineData(double.MinValue)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.NaN)]
    public void ExpIsWithinOneUlpOfTheRuntimesOnTheEdges(double x) => AssertWithinOneUlp(Math.Exp, Maths.Exp, [x]);

    [Fact]
    public void LogIsWithinOneUlpOfTheRuntimesOnADenseGrid()
    {
        // Normal and exponential draws take the logarithm of a uniform draw on (0, 1).
        AssertWithinOneUlp(Math.Log, Maths.Log, Grid(0, 1, 1_000_001).Skip(1));
        AssertWithinOneUlp(Math.Log, Maths.Log, Enumerable.Range(-1000, 2001).Select(k => 1 + (k * Math.ScaleB(1, -52))));

        // Every binade, from the smallest subnormal to the largest double, at 64 points each.
        AssertWithinOneUlp(Math.Log, Maths.Log, Enumerable.Range(-1074, 2098).SelectMany(e => Enumerable.Range(0, 64).Select(j => Math.ScaleB(1 + (j / 64.0), e))));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(2.0)]
    [InlineData(0.5)]
    [InlineData(0.9999999999999999)]
    [InlineData(1.0000000000000002)]
    [InlineData(1.4142135623730951)]
    [InlineData(0.7071067811865476)]
    [InlineData(double.Epsilon)]
    [InlineData(2.2250738585072014E-308)]
    [InlineData(2.225073858507201E-308)]
    [InlineData(1.1102230246251565E-16)]
    [InlineData(0.9)]
    [InlineData(1e300)]
    [InlineData(double.MaxValue)]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.NaN)]
    public void LogIsWithinOneUlpOfTheRuntimesOnTheEdges(double x) => AssertWithinOneUlp(Math.Log, Maths.Log, [x]);

    [Fact]
    public void CosIsWithinOneUlpOfTheRuntimesOnADenseGrid()
    {
        // Normal draws take the cosine of 2π times a uniform draw.
        AssertWithinOneUlp(Math.Cos, Maths.Cos, Grid(0, 2 * Math.PI, 1_000_001));
        AssertWithinOneUlp(Math.Cos, Maths.Cos, Grid(-2_000_000, 2_000_000, 200_001));

        // Every binade from 1 up, where large arguments are reduced exactly, at 16 points each.
        AssertWithinOneUlp(Math.Cos, Maths.Cos, Enumerable.Range(0, 1024).SelectMany(e => Enumerable.Range(0, 16).Select(j => Math.ScaleB(1 + (j / 16.0) + (e / 4096.0), e))));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(double.Epsilon)]
    [InlineData(-double.Epsilon)]
    [InlineData(1e-8)]
    [InlineData(1.0)]
    [InlineData(-1.0)]
    [InlineData(Math.PI / 4)]
    [InlineData(Math.PI / 2)]
    [InlineData(Math.PI)]
    [InlineData(3 * Math.PI / 2)]
    [InlineData(2 * Math.PI)]
    [InlineData(1048575.9999999999)]
    [InlineData(1048576.0)]
    [InlineData(-1048576.0)]
    [InlineData(1e22)]
    [InlineData(1e300)]
    [InlineData(double.MaxValue)]
    [InlineData(double.MinValue)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.NaN)]
    public void CosIsWithinOneUlpOfTheRuntimesOnTheEdges(double x) => AssertWithinOneUlp(Math.Cos, Maths.Cos, [x]);

    /// <summary>
    /// Exactly rounded results, worked out to 300 bits with mpmath. The runtime's maths library on Windows gives the
    /// neighbouring double for the first two of each, so these pin the core's own results, not the runtime's.
    /// </summary>
    [Theory]
    [InlineData("exp", -59.99871, 8.767813950569083e-27)]
    [InlineData("exp", -59.9016, 9.661969513607292e-27)]
    [InlineData("exp", 1.0, 2.718281828459045)]
    [InlineData("exp", -745.1332191019411, 5e-324)]
    [InlineData("log", 0.9442058030378064, -0.05741112490514045)]
    [InlineData("log", 0.8404271379381225, -0.17384501884045997)]
    [InlineData("log", 5e-324, -744.4400719213812)]
    [InlineData("log", 1.7976931348623157e308, 709.782712893384)]
    [InlineData("cos", 2.2782776750705978, -0.6499216561069806)]
    [InlineData("cos", 3.977941072218316, -0.6701774947585354)]
    [InlineData("cos", 1e22, 0.523214785395139)]
    [InlineData("cos", 1e300, -0.5753861119575491)]
    [InlineData("cos", 1.7976931348623157e308, -0.9999876894265599)]
    public void ResultsAreExactlyRounded(string function, double x, double expected)
    {
        Func<double, double> maths = function switch
        {
            "exp" => Maths.Exp,
            "log" => Maths.Log,
            _ => Maths.Cos,
        };

        Assert.Equal(BitConverter.DoubleToInt64Bits(expected), BitConverter.DoubleToInt64Bits(maths(x)));
    }

    /// <summary><paramref name="count"/> evenly spaced points from <paramref name="from"/> to <paramref name="to"/>.</summary>
    private static IEnumerable<double> Grid(double from, double to, int count) =>
        Enumerable.Range(0, count).Select(i => from + ((to - from) * i / (count - 1)));

    private static void AssertWithinOneUlp(Func<double, double> expected, Func<double, double> actual, IEnumerable<double> inputs)
    {
        foreach (double x in inputs)
        {
            double want = expected(x);
            double got = actual(x);
            Assert.True(UlpsApart(want, got) <= 1, $"At {x:R}: expected {want:R}, got {got:R}.");
        }
    }

    /// <summary>How many representable doubles lie between two results; NaN only matches NaN.</summary>
    private static ulong UlpsApart(double a, double b)
    {
        if (double.IsNaN(a) || double.IsNaN(b))
        {
            return double.IsNaN(a) && double.IsNaN(b) ? 0 : ulong.MaxValue;
        }

        long x = Ordered(a), y = Ordered(b);
        return x > y ? (ulong)(x - y) : (ulong)(y - x);

        // Maps doubles onto integers in the same order, with both zeros on 0.
        static long Ordered(double d)
        {
            long bits = BitConverter.DoubleToInt64Bits(d);
            return bits < 0 ? long.MinValue - bits : bits;
        }
    }
}
