using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Numerics;

namespace LotrTactics.Core.Randomness;

/// <summary>
/// A named stream of draws, such as one per kind of contest. Its identifier is the first eight bytes
/// (little-endian) of the SHA-256 of the UTF-8 name, so it never depends on the process.
/// </summary>
public readonly record struct RandomStream(ulong Id, string Name)
{
    public static RandomStream Named(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return new RandomStream(HashToUInt64(name), name);
    }

    internal static ulong HashToUInt64(string text)
    {
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(Encoding.UTF8.GetBytes(text), digest);
        return BinaryPrimitives.ReadUInt64LittleEndian(digest);
    }
}

/// <summary>
/// The address of one draw: which stream, which entity (a character, a company, an anchor), which tick
/// and which draw within that slot.
/// </summary>
public readonly record struct DrawKey(RandomStream Stream, ulong Entity, ulong Tick, ulong Index);

/// <summary>
/// Keyed draws on Philox4x64-10, copied from new-tellus (ADR-0004). Philox key = (seed, stream id);
/// counter = (entity, tick, index, 0). Word 3 of the counter is reserved and always zero.
/// Because every draw is addressed rather than sequenced, the same key always gives the same draw:
/// the order in which a run evaluates things never changes a draw, and two runs of one scenario and
/// seed that differ only in their fate placements still share every draw they both make.
/// It also keeps the chances of the contests it has worked out (<see cref="ChanceAt"/>) and the keys of the ids it has
/// turned into words of a key, for the run whose draws these are. Neither changes a draw.
/// </summary>
public sealed class KeyedRandom
{
    private const double TwoToMinus53 = 1.0 / 9007199254740992.0;

    private readonly WorkCounter _work;
    private readonly Dictionary<string, ulong> _keys = new(StringComparer.Ordinal);
    private readonly Dictionary<double, double> _chances = [];
    private ContestCurve? _curve;

    public KeyedRandom(ulong seed)
        : this(seed, new WorkCounter())
    {
    }

    /// <param name="work">Counts the ids turned into keys and the chances worked out, for the run whose draws these are.</param>
    internal KeyedRandom(ulong seed, WorkCounter work)
    {
        Seed = seed;
        _work = work;
    }

    public ulong Seed { get; }

    public static ulong SeedFromText(string text) => RandomStream.HashToUInt64(text);

    /// <summary>
    /// The chance <paramref name="curve"/> gives a contest with <paramref name="difference"/> between its ratings, modifiers
    /// among them. It is kept for the next such contest, since most are between ratings a few points apart.
    /// </summary>
    internal double ChanceAt(double difference, ContestCurve curve)
    {
        if (!ReferenceEquals(curve, _curve))
        {
            _chances.Clear();
            _curve = curve;
        }

        if (!_chances.TryGetValue(difference, out double chance))
        {
            _work.WorkedOutChance();
            _chances.Add(difference, chance = curve.ChanceAt(difference));
        }

        return chance;
    }

    /// <summary>
    /// <paramref name="id"/> as a word of a <see cref="DrawKey"/> (<see cref="EntityKey"/>), kept for the next draw with it.
    /// </summary>
    internal ulong KeyOf(string id)
    {
        if (!_keys.TryGetValue(id, out ulong key))
        {
            _work.HashedId();
            _keys.Add(id, key = EntityKey.Of(id));
        }

        return key;
    }

    public Philox4x64Block Block(in DrawKey key) =>
        Philox4x64.Generate(
            new Philox4x64Block(key.Entity, key.Tick, key.Index, 0UL),
            new PhiloxKey(Seed, key.Stream.Id));

    public ulong NextUInt64(in DrawKey key) => Block(key).X0;

    /// <summary>Uniform on [0, 1) with 53 random bits.</summary>
    public double Uniform(in DrawKey key) => (Block(key).X0 >> 11) * TwoToMinus53;

    /// <summary>Uniform on the open interval (0, 1); never returns 0 or 1.</summary>
    public double UniformOpen(in DrawKey key) => ((Block(key).X0 >> 11) + 0.5) * TwoToMinus53;

    /// <summary>
    /// Standard normal by Box–Muller from words X0 and X1 of one block: √(−2 ln u₁) · cos(2π u₂), with
    /// u₁, u₂ on the open interval (0, 1). The logarithm and cosine are the core's own (<see cref="Maths"/>). One draw
    /// per key, so a draw is never shared between two addresses.
    /// </summary>
    public double Normal(in DrawKey key)
    {
        var b = Block(key);
        double u1 = ((b.X0 >> 11) + 0.5) * TwoToMinus53;
        double u2 = ((b.X1 >> 11) + 0.5) * TwoToMinus53;
        return Math.Sqrt(-2.0 * Maths.Log(u1)) * Maths.Cos(2.0 * Math.PI * u2);
    }

    /// <summary>Exponential with mean 1: −ln u, u on the open interval (0, 1).</summary>
    public double Exponential(in DrawKey key) => -Maths.Log(UniformOpen(key));
}
