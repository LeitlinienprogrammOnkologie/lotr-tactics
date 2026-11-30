using LotrTactics.Core.Contests;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Beliefs;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Contests;

/// <summary>
/// A contest's chance of success is a logistic curve of the rating difference plus modifiers (design §9), whose
/// steepness is scenario data (design §16): 0.5 unless the scenario says otherwise.
/// </summary>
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
        Assert.Equal(expected, ContestCurve.Default.Chance(rating, opposing, modifiers), precision: 12);
    }

    [Theory]
    [InlineData(null, 6, 5, 0.6224593312018546)]   // the default steepness of 0.5: 1 / (1 + e^-0.5)
    [InlineData("1", 6, 5, 0.7310585786300049)]    // 1 / (1 + e^-1)
    [InlineData("0.25", 9, 5, 0.7310585786300049)]
    public void TheCurvesSteepnessComesFromTheScenario(string? steepness, int rating, int opposing, double expected)
    {
        var scenario = TestScenario.Load(WithSteepness(TestScenario.Json(start: "23 September 3018", end: "30 October 3018"), steepness));

        Assert.Equal(expected, scenario.ContestCurve.Chance(rating, opposing), precision: 12);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.5")]
    public void ASteepnessOfZeroOrLessIsRejected(string steepness)
    {
        var problem = Assert.Throws<ScenarioException>(
            () => TestScenario.Load(WithSteepness(TestScenario.Json(start: "23 September 3018", end: "30 October 3018"), steepness)));

        Assert.Contains($"contests.steepness must be more than 0, but is {steepness}.", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ARunSettlesItsContestsOnItsScenariosCurve()
    {
        // The lookout's perception of 6 against the walkers' stealth of 5 spots them with a chance of 0.731 on a curve of
        // steepness 1, where the default curve would give 0.622.
        var scenario = WatchScenario.Load(WithSteepness(WatchScenario.Json(walkersGo: "brookend", watcherPerception: 1, lookoutPerception: 6), "1"));
        const int Seeds = 2000;

        int spotted = 0;
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTicks(2);
            spotted += run.BeliefsOf(WatchScenario.Watchers).WhereIsCompany("walkers") is null ? 0 : 1;
        }

        Assert.Equal(0.731, spotted / (double)Seeds, tolerance: 0.03);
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

    /// <summary>Gives the scenario <paramref name="json"/> a contest curve of <paramref name="steepness"/>, or leaves it without one.</summary>
    private static string WithSteepness(string json, string? steepness) =>
        steepness is null
            ? json
            : json.Replace("\"endConditions\": [", $"\"contests\": {{ \"steepness\": {steepness} }},\n  \"endConditions\": [", StringComparison.Ordinal);

    private static List<bool> Settle(KeyedRandom random, int rating, int opposing, int count) =>
        Enumerable.Range(0, count)
            .Select(i => ContestCurve.Default.Succeeds(random, new DrawKey(Stream, Entity: 3, Tick: (ulong)i, Index: 0), rating, opposing))
            .ToList();

    private static readonly RandomStream Stream = RandomStream.Named("contest-test");
}
