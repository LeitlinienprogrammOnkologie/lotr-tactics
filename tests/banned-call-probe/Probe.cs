namespace BannedCallProbe;

/// <summary>
/// Calls every banned symbol, one per line. Each line ends with "RS0030:" and the symbol's
/// documentation ID as written in BannedSymbols.txt; BuildRuleTests checks that every
/// marked line, and nothing else, fails the build.
/// </summary>
public static class Probe
{
    public static int Random() => new System.Random(1).Next(); // RS0030: T:System.Random
    public static int Crypto() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(6); // RS0030: T:System.Security.Cryptography.RandomNumberGenerator
    public static Guid NewGuid() => Guid.NewGuid(); // RS0030: M:System.Guid.NewGuid
    public static DateTime Now() => DateTime.Now; // RS0030: P:System.DateTime.Now
    public static DateTime UtcNow() => DateTime.UtcNow; // RS0030: P:System.DateTime.UtcNow
    public static DateTime Today() => DateTime.Today; // RS0030: P:System.DateTime.Today
    public static DateTimeOffset OffsetNow() => DateTimeOffset.Now; // RS0030: P:System.DateTimeOffset.Now
    public static DateTimeOffset OffsetUtcNow() => DateTimeOffset.UtcNow; // RS0030: P:System.DateTimeOffset.UtcNow
    public static TimeProvider Clock() => TimeProvider.System; // RS0030: P:System.TimeProvider.System
    public static int TickCount() => Environment.TickCount; // RS0030: P:System.Environment.TickCount
    public static long TickCount64() => Environment.TickCount64; // RS0030: P:System.Environment.TickCount64
    public static int Processors() => Environment.ProcessorCount; // RS0030: P:System.Environment.ProcessorCount
    public static long Timestamp() => System.Diagnostics.Stopwatch.GetTimestamp(); // RS0030: T:System.Diagnostics.Stopwatch
    public static int Combine(int a, int b) => HashCode.Combine(a, b); // RS0030: T:System.HashCode
    public static int StringHash(string text) => text.GetHashCode(); // RS0030: M:System.String.GetHashCode
    public static int StringHashComparison(string text) => text.GetHashCode(StringComparison.Ordinal); // RS0030: M:System.String.GetHashCode(System.StringComparison)
    public static int SpanHash(string text) => string.GetHashCode(text.AsSpan()); // RS0030: M:System.String.GetHashCode(System.ReadOnlySpan{System.Char})
    public static int SpanHashComparison(string text) => string.GetHashCode(text.AsSpan(), StringComparison.Ordinal); // RS0030: M:System.String.GetHashCode(System.ReadOnlySpan{System.Char},System.StringComparison)
    public static int ComparerHash(string text) => StringComparer.Ordinal.GetHashCode(text); // RS0030: M:System.StringComparer.GetHashCode(System.String)
    public static int ComparerObjectHash(object item) => StringComparer.Ordinal.GetHashCode(item); // RS0030: M:System.StringComparer.GetHashCode(System.Object)
    public static int ObjectHash(object item) => item.GetHashCode(); // RS0030: M:System.Object.GetHashCode
    public static int IdentityHash(object item) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(item); // RS0030: M:System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(System.Object)
    public static void Loop() => System.Threading.Tasks.Parallel.For(0, 2, _ => { }); // RS0030: T:System.Threading.Tasks.Parallel
    public static int[] AsParallel(int[] items) => items.AsParallel().ToArray(); // RS0030: T:System.Linq.ParallelEnumerable
    public static double MathExp() => Math.Exp(2.0); // RS0030: M:System.Math.Exp(System.Double)
    public static double MathLog() => Math.Log(2.0); // RS0030: M:System.Math.Log(System.Double)
    public static double MathLogBase() => Math.Log(2.0, 2.0); // RS0030: M:System.Math.Log(System.Double,System.Double)
    public static double MathLog2() => Math.Log2(2.0); // RS0030: M:System.Math.Log2(System.Double)
    public static double MathLog10() => Math.Log10(2.0); // RS0030: M:System.Math.Log10(System.Double)
    public static double MathPow() => Math.Pow(2.0, 2.0); // RS0030: M:System.Math.Pow(System.Double,System.Double)
    public static double MathSin() => Math.Sin(2.0); // RS0030: M:System.Math.Sin(System.Double)
    public static double MathCos() => Math.Cos(2.0); // RS0030: M:System.Math.Cos(System.Double)
    public static double MathTan() => Math.Tan(2.0); // RS0030: M:System.Math.Tan(System.Double)
    public static (double, double) MathSinCos() => Math.SinCos(2.0); // RS0030: M:System.Math.SinCos(System.Double)
    public static double MathAsin() => Math.Asin(2.0); // RS0030: M:System.Math.Asin(System.Double)
    public static double MathAcos() => Math.Acos(2.0); // RS0030: M:System.Math.Acos(System.Double)
    public static double MathAtan() => Math.Atan(2.0); // RS0030: M:System.Math.Atan(System.Double)
    public static double MathAtan2() => Math.Atan2(2.0, 2.0); // RS0030: M:System.Math.Atan2(System.Double,System.Double)
    public static double MathSinh() => Math.Sinh(2.0); // RS0030: M:System.Math.Sinh(System.Double)
    public static double MathCosh() => Math.Cosh(2.0); // RS0030: M:System.Math.Cosh(System.Double)
    public static double MathTanh() => Math.Tanh(2.0); // RS0030: M:System.Math.Tanh(System.Double)
    public static double MathAsinh() => Math.Asinh(2.0); // RS0030: M:System.Math.Asinh(System.Double)
    public static double MathAcosh() => Math.Acosh(2.0); // RS0030: M:System.Math.Acosh(System.Double)
    public static double MathAtanh() => Math.Atanh(2.0); // RS0030: M:System.Math.Atanh(System.Double)
    public static double MathCbrt() => Math.Cbrt(2.0); // RS0030: M:System.Math.Cbrt(System.Double)
    public static double MathReciprocalEstimate() => Math.ReciprocalEstimate(2.0); // RS0030: M:System.Math.ReciprocalEstimate(System.Double)
    public static double MathReciprocalSqrtEstimate() => Math.ReciprocalSqrtEstimate(2.0); // RS0030: M:System.Math.ReciprocalSqrtEstimate(System.Double)
    public static float MathFExp() => MathF.Exp(2f); // RS0030: M:System.MathF.Exp(System.Single)
    public static float MathFLog() => MathF.Log(2f); // RS0030: M:System.MathF.Log(System.Single)
    public static float MathFLogBase() => MathF.Log(2f, 2f); // RS0030: M:System.MathF.Log(System.Single,System.Single)
    public static float MathFLog2() => MathF.Log2(2f); // RS0030: M:System.MathF.Log2(System.Single)
    public static float MathFLog10() => MathF.Log10(2f); // RS0030: M:System.MathF.Log10(System.Single)
    public static float MathFPow() => MathF.Pow(2f, 2f); // RS0030: M:System.MathF.Pow(System.Single,System.Single)
    public static float MathFSin() => MathF.Sin(2f); // RS0030: M:System.MathF.Sin(System.Single)
    public static float MathFCos() => MathF.Cos(2f); // RS0030: M:System.MathF.Cos(System.Single)
    public static float MathFTan() => MathF.Tan(2f); // RS0030: M:System.MathF.Tan(System.Single)
    public static (float, float) MathFSinCos() => MathF.SinCos(2f); // RS0030: M:System.MathF.SinCos(System.Single)
    public static float MathFAsin() => MathF.Asin(2f); // RS0030: M:System.MathF.Asin(System.Single)
    public static float MathFAcos() => MathF.Acos(2f); // RS0030: M:System.MathF.Acos(System.Single)
    public static float MathFAtan() => MathF.Atan(2f); // RS0030: M:System.MathF.Atan(System.Single)
    public static float MathFAtan2() => MathF.Atan2(2f, 2f); // RS0030: M:System.MathF.Atan2(System.Single,System.Single)
    public static float MathFSinh() => MathF.Sinh(2f); // RS0030: M:System.MathF.Sinh(System.Single)
    public static float MathFCosh() => MathF.Cosh(2f); // RS0030: M:System.MathF.Cosh(System.Single)
    public static float MathFTanh() => MathF.Tanh(2f); // RS0030: M:System.MathF.Tanh(System.Single)
    public static float MathFAsinh() => MathF.Asinh(2f); // RS0030: M:System.MathF.Asinh(System.Single)
    public static float MathFAcosh() => MathF.Acosh(2f); // RS0030: M:System.MathF.Acosh(System.Single)
    public static float MathFAtanh() => MathF.Atanh(2f); // RS0030: M:System.MathF.Atanh(System.Single)
    public static float MathFCbrt() => MathF.Cbrt(2f); // RS0030: M:System.MathF.Cbrt(System.Single)
    public static float MathFReciprocalEstimate() => MathF.ReciprocalEstimate(2f); // RS0030: M:System.MathF.ReciprocalEstimate(System.Single)
    public static float MathFReciprocalSqrtEstimate() => MathF.ReciprocalSqrtEstimate(2f); // RS0030: M:System.MathF.ReciprocalSqrtEstimate(System.Single)
}
