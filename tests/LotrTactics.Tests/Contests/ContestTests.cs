using LotrTactics.Core.Contests;
using LotrTactics.Core.Randomness;

namespace LotrTactics.Tests.Contests;

/// <summary>A contest's chance of success is a logistic curve of the rating difference plus modifiers (design §9).</summary>
public class ContestTests
{
    [Theory]
    [InlineData(5, 5, 0, 0.5)]
    [InlineData(7, 5, 0, 0.7310585786300049)] // 1 / (1 + e^-1)
    [InlineData(5, 7, 0, 0.2689414213699951)]
    [InlineData(5, 5, 2, 0.7310585786300049)]
    [InlineData(7, 5, -2, 0.5)]
    [InlineData(10, 1, 0, 0.9890130573694068)] // 1 / (1 + e^-4.5)
    public void TheChanceIsALogisticCurveOfTheRatingDifferencePlusModifiers(int rating, int opposing, double modifiers, double expected)
    {
        Assert.Equal(expected, Contest.Chance(rating, opposing, modifiers), precision: 12);
    }

    [Fact]
    public void TheSameKeyAlwaysSettlesAContestTheSameWay()
    {
        var outcomes = Settle(new KeyedRandom(seed: 7), rating: 6, opposing: 5, count: 200);
        var again = Settle(new KeyedRandom(seed: 7), rating: 6, opposing: 5, count: 200);

        Assert.Equal(outcomes, again);
        Assert.Contains(true, outcomes);
        Assert.Contains(false, outcomes);
    }

    [Theory]
    [InlineData(5, 5, 0.5)]
    [InlineData(8, 4, 0.8807970779778823)] // 1 / (1 + e^-2)
    [InlineData(2, 6, 0.11920292202211755)]
    public void AcrossManyKeysAContestSucceedsAsOftenAsItsChance(int rating, int opposing, double chance)
    {
        const int Count = 20_000;

        int successes = Settle(new KeyedRandom(seed: 1), rating, opposing, Count).Count(won => won);

        Assert.Equal(chance, successes / (double)Count, tolerance: 0.015);
    }

    private static List<bool> Settle(KeyedRandom random, int rating, int opposing, int count) =>
        Enumerable.Range(0, count)
            .Select(i => Contest.Succeeds(random, new DrawKey(Stream, Entity: 3, Tick: (ulong)i, Index: 0), rating, opposing))
            .ToList();

    private static readonly RandomStream Stream = RandomStream.Named("contest-test");
}
