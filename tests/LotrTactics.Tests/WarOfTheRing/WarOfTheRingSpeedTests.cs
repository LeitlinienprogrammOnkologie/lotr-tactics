using System.Globalization;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GeneratedWorlds;
using LotrTactics.Tests.GoldenRuns;
using Xunit.Abstractions;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The whole world's speed check (design §15; milestone 5's spec, "Testing Decisions"; ticket 29): 1,000 runs of the War of
/// the Ring, each played until its war has its verdict, as <c>batch</c> plays them, take at most 50 times as long as the
/// reference batch, the road to Rivendell's 1,000 runs, so that the war can be tuned by batch runs. It's the generated world's
/// check (<see cref="WorldSpeedTests"/>), with the same reference, the same limit and the same way of timing, on the world
/// that the generated one stood in for.
/// </summary>
/// <remarks>
/// Both are timed in turns by the process's CPU time, the whole reference batch before 20 of the war's runs each time, with
/// other seeds for each turn. Most runs are decided in the first year: by the Nine bringing the Ring to Barad-dûr in
/// November or December 3018, or by Frodo bringing it there once his will is spent, about July 3019. So runs to the verdict
/// aren't the generated world's half-year runs, and a report beside the check times the war's runs for half a year
/// (<see cref="HalfYearRunsOfTheWarAsAMultipleOfTheReferenceBatch"/>).
/// </remarks>
[Collection(MeasuredAloneCollection.Name)]
public class WarOfTheRingSpeedTests(ITestOutputHelper output)
{
    private const int BatchRuns = 1000;

    private const int Turns = 8;

    private const int WarRunsATurn = 20;

    [Fact]
    public void AThousandRunsOfTheWarToTheirVerdictsTakeAtMostFiftyTimesTheReferenceBatch()
    {
        var road = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);
        var war = WarOfTheRing.Scenario;
        TimedRuns.LetThemSettle(road, (first, runs) => TimedRuns.PlayToVerdicts(war, first, runs));

        var (reference, runs) = TimedRuns.InTurns(road, BatchRuns, Turns, WarRunsATurn, (first, count) => TimedRuns.PlayToVerdicts(war, first, count));

        double times = runs * ((double)BatchRuns / WarRunsATurn) / reference;
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"The reference batch took {(reference / Turns).TotalSeconds:0.000} s of CPU time, and a run of the war to its verdict {(runs / (Turns * WarRunsATurn)).TotalMilliseconds:0.0} ms: {BatchRuns} take {times:0.0} times as long."));
        Assert.True(
            times <= WorldSpeedTests.MostTimesTheReference,
            $"{BatchRuns} runs of the War of the Ring to their verdicts take {times:0.0} times as long as the reference batch, over {WorldSpeedTests.MostTimesTheReference}.");
    }

    /// <summary>
    /// A report, not a check (milestone 5's whole-branch review): 1,000 runs of the war, each played for half a year as the
    /// generated world's are (<see cref="WorldSpeedTests.HalfYear"/> days) or to its end if that comes sooner, as a multiple of
    /// the same reference batch, timed in the same way. A run whose war has its verdict sooner plays on to the half year.
    /// </summary>
    [ReportFact]
    public void HalfYearRunsOfTheWarAsAMultipleOfTheReferenceBatch()
    {
        var road = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);
        var war = WarOfTheRing.Scenario;
        TimedRuns.LetThemSettle(road, (first, runs) => PlayHalfYears(war, first, runs));

        var (reference, runs) = TimedRuns.InTurns(road, BatchRuns, Turns, WarRunsATurn, (first, count) => PlayHalfYears(war, first, count));

        int timed = Turns * WarRunsATurn;
        int endedSooner = Enumerable.Range(1, timed).Count(seed => HalfYear(war, seed).IsOver);
        double times = runs * ((double)BatchRuns / WarRunsATurn) / reference;
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"The reference batch took {(reference / Turns).TotalSeconds:0.000} s of CPU time, and a half-year run of the war {(runs / timed).TotalMilliseconds:0.0} ms: {BatchRuns} take {times:0.0} times as long. {endedSooner} of the {timed} runs timed ended before the half year."));
    }

    private static void PlayHalfYears(Scenario war, int firstSeed, int runs)
    {
        for (int i = 0; i < runs; i++)
        {
            HalfYear(war, firstSeed + i);
        }
    }

    /// <summary>The run of <paramref name="seed"/>, played for half a year or to its end if that comes sooner.</summary>
    private static Run HalfYear(Scenario war, int seed)
    {
        var run = Run.Start(war, (ulong)seed);
        while (!run.IsOver && run.Tick < WorldSpeedTests.HalfYear)
        {
            run.SimulateTick();
        }

        return run;
    }
}
