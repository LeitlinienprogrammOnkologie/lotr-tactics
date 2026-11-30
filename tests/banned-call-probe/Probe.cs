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
}
