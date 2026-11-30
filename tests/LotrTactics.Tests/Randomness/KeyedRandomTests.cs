using LotrTactics.Core.Randomness;

namespace LotrTactics.Tests.Randomness;

/// <summary>
/// The keyed random source, copied from new-tellus with its tests (ADR-0004). The vectors below are the
/// same as there, so the copy is checked to draw bit for bit what the original draws.
/// </summary>
public class KeyedRandomTests
{
    /// <summary>
    /// Philox4x64-10 known answers from Salmon, Moraes, Dror and Shaw (2011), "Parallel random numbers: as easy as
    /// 1, 2, 3", Random123 distribution, examples/kat_vectors, rows "philox4x64 10".
    /// </summary>
    public static TheoryData<ulong[], ulong[], ulong[]> PublishedPhiloxVectors => new()
    {
        {
            [0x0000000000000000UL, 0x0000000000000000UL, 0x0000000000000000UL, 0x0000000000000000UL],
            [0x0000000000000000UL, 0x0000000000000000UL],
            [0x16554d9eca36314cUL, 0xdb20fe9d672d0fdcUL, 0xd7e772cee186176bUL, 0x7e68b68aec7ba23bUL]
        },
        {
            [0xffffffffffffffffUL, 0xffffffffffffffffUL, 0xffffffffffffffffUL, 0xffffffffffffffffUL],
            [0xffffffffffffffffUL, 0xffffffffffffffffUL],
            [0x87b092c3013fe90bUL, 0x438c3c67be8d0224UL, 0x9cc7d7c69cd777b6UL, 0xa09caebf594f0ba0UL]
        },
        {
            [0x243f6a8885a308d3UL, 0x13198a2e03707344UL, 0xa4093822299f31d0UL, 0x082efa98ec4e6c89UL],
            [0x452821e638d01377UL, 0xbe5466cf34e90c6cUL],
            [0xa528f45403e61d95UL, 0x38c72dbd566e9788UL, 0xa5a1610e72fd18b5UL, 0x57bd43b5e52b7fe6UL]
        },
    };

    /// <summary>
    /// Five keyed draws (seed, stream, entity, tick, index), pinned from an independent numpy and hashlib
    /// implementation of the keying scheme (tools/gen_key_vectors.py). The stream names are arbitrary.
    /// </summary>
    public static TheoryData<ulong, string, ulong, ulong, ulong, ulong, ulong[]> PinnedKeyVectors => new()
    {
        { 0x0000000000000000UL, "mesh.jitter", 0UL, 0UL, 0UL, 0xF0DD196EABA040E4UL, [0xD71F7CE917A7F288UL, 0x1C05A0F8539801B6UL, 0x32E8B7EAD3837AD9UL, 0x1CC0B4D78D999488UL] },
        { 0x0000000000000001UL, "climate.noise", 19361UL, 0UL, 0UL, 0xF108AB4DA410CD13UL, [0xED99FB6F5AD1F2E2UL, 0x62427E374388A757UL, 0xE02095646FB7549AUL, 0x27EE5EC9C95BA326UL] },
        { 0x00000000013528F5UL, "carbon.degassing", 12345UL, 1000000UL, 7UL, 0x3034162AC5D58389UL, [0xFBB418464A779C28UL, 0x6FDA6522B7518084UL, 0x55DE08F849B2C4F3UL, 0x38C58838F524DD9BUL] },
        { 0xFFFFFFFFFFFFFFFFUL, "biosphere.seeding", 309761UL, 4294967295UL, 3UL, 0x83796712918CD167UL, [0xE0A7DAEB619EEBA8UL, 0x883297811C118520UL, 0x6FAA88E1392526FCUL, 0x7CA3C1668D2FE754UL] },
        { 0x0123456789ABCDEFUL, "", 1UL, 2UL, 3UL, 0x141CFC9842C4B0E3UL, [0x3753AB33E93C0F3CUL, 0x63317A5B1F3C27B0UL, 0x336DBEA2DD7E2FBFUL, 0x45F8CC542E449942UL] },
    };

    [Theory]
    [MemberData(nameof(PublishedPhiloxVectors))]
    public void PublishedPhiloxVectorsReproduce(ulong[] counter, ulong[] key, ulong[] output)
    {
        var got = Philox4x64.Generate(new Philox4x64Block(counter[0], counter[1], counter[2], counter[3]), new PhiloxKey(key[0], key[1]));

        Assert.Equal(new Philox4x64Block(output[0], output[1], output[2], output[3]), got);
    }

    [Theory]
    [MemberData(nameof(PinnedKeyVectors))]
    public void PinnedKeyVectorsReproduce(ulong seed, string streamName, ulong entity, ulong tick, ulong index, ulong streamId, ulong[] output)
    {
        var stream = RandomStream.Named(streamName);
        var block = new KeyedRandom(seed).Block(new DrawKey(stream, entity, tick, index));

        Assert.Equal(streamId, stream.Id);
        Assert.Equal(new Philox4x64Block(output[0], output[1], output[2], output[3]), block);
    }

    [Fact]
    public void TheSameKeyAlwaysGivesTheSameDraw()
    {
        var key = new DrawKey(RandomStream.Named("test.repeat"), 42, 9, 1);
        var rng = new KeyedRandom(2026);

        var first = rng.Block(key);
        _ = rng.Block(new DrawKey(key.Stream, 43, 9, 1));

        Assert.Equal(first, rng.Block(key));
        Assert.Equal(first, new KeyedRandom(2026).Block(key));
        Assert.Equal(first, new KeyedRandom(2026).Block(new DrawKey(RandomStream.Named("test.repeat"), 42, 9, 1)));
    }

    [Fact]
    public void DrawsDependOnlyOnTheirKey()
    {
        var stream = RandomStream.Named("test.order");
        var rng = new KeyedRandom(7);
        var forward = Enumerable.Range(0, 100).Select(i => rng.Uniform(new DrawKey(stream, (ulong)i, 3, 0))).ToArray();
        var backward = Enumerable.Range(0, 100).Reverse().Select(i => rng.Uniform(new DrawKey(stream, (ulong)i, 3, 0))).Reverse().ToArray();
        Assert.Equal(forward, backward);
        Assert.NotEqual(rng.Uniform(new DrawKey(stream, 0, 3, 0)), new KeyedRandom(8).Uniform(new DrawKey(stream, 0, 3, 0)));
        Assert.NotEqual(rng.Uniform(new DrawKey(stream, 0, 3, 0)), rng.Uniform(new DrawKey(RandomStream.Named("other"), 0, 3, 0)));
    }

    [Fact]
    public void UniformDrawsStayInRangeAndAreUnbiased()
    {
        var stream = RandomStream.Named("test.uniform");
        var rng = new KeyedRandom(11);
        double sum = 0;
        const int n = 200_000;
        for (int i = 0; i < n; i++)
        {
            double u = rng.Uniform(new DrawKey(stream, (ulong)i, 0, 0));
            double o = rng.UniformOpen(new DrawKey(stream, (ulong)i, 0, 0));
            Assert.InRange(u, 0.0, Math.BitDecrement(1.0));
            Assert.True(o > 0.0 && o < 1.0);
            sum += u;
        }

        Assert.InRange(sum / n, 0.5 - (4.0 * 0.2887 / Math.Sqrt(n)), 0.5 + (4.0 * 0.2887 / Math.Sqrt(n)));
    }
}
