using LotrTactics.Core.Batches;

namespace LotrTactics.Tests.Batches;

public class SeedRangeTests
{
    [Fact]
    public void ARangeHoldsItsSeedsFromTheFirstUpInOrder()
    {
        var seeds = new SeedRange(First: 41, Count: 3);

        Assert.Equal([41UL, 42, 43], seeds.InOrder());
        Assert.Equal(43UL, seeds.Last);
    }

    [Fact]
    public void ARangeCanEndOnTheLargestSeed()
    {
        Assert.Equal([ulong.MaxValue - 1, ulong.MaxValue], new SeedRange(ulong.MaxValue - 1, 2).InOrder());
    }

    [Theory]
    [InlineData(1UL, 0)]
    [InlineData(1UL, -1)]
    [InlineData(ulong.MaxValue, 2)]
    public void ARangeHoldsAtLeastOneSeedAndNoneBeyondTheLargest(ulong first, int count)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SeedRange(first, count));
    }
}
