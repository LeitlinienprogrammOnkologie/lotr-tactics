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
    [InlineData(1, new[] { 10 })]
    [InlineData(2, new[] { 5, 5 })]
    [InlineData(4, new[] { 3, 3, 2, 2 })]
    [InlineData(10, new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 })]
    [InlineData(11, new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 })]
    public void ARangeIsSharedOutIntoBlocksThatFollowOneAnotherAsEvenInSizeAsTheyCanBe(int blocks, int[] sizes)
    {
        var range = new SeedRange(First: 41, Count: 10);

        var shared = range.InBlocks(blocks);

        Assert.Equal(sizes, shared.Select(b => b.Count));
        Assert.Equal(range.InOrder(), shared.SelectMany(b => b.InOrder()));
    }

    [Fact]
    public void ARangeUpToTheLargestSeedIsSharedOutToo()
    {
        Assert.Equal(
            [new SeedRange(ulong.MaxValue - 2, 2), new SeedRange(ulong.MaxValue, 1)],
            new SeedRange(ulong.MaxValue - 2, 3).InBlocks(2));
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
