using System.Globalization;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;
using Xunit.Abstractions;

namespace LotrTactics.Tests.GeneratedWorlds;

/// <summary>
/// The world's speed check (design §15): 1,000 half-year runs of the generated world at the planned size take at most 50 times
/// as long as the reference batch, the road to Rivendell's 1,000 runs, so that a world of its size can be tuned by batch runs.
/// As a multiple of a batch timed beside it in the same process, it asks the same of a slow machine as of a fast one.
/// </summary>
/// <remarks>
/// <para>
/// Both are timed in turns, the reference before the world each time, so that whatever else the machine does weighs on both
/// alike, and by the process's CPU time. The whole reference batch is played in each turn, and a part of the world's, for which
/// other seeds stand in each time.
/// </para>
/// <para>
/// The collection it is in runs by itself, once the suite's other tests have finished, so that none of theirs is in the time.
/// </para>
/// </remarks>
[Collection(MeasuredAloneCollection.Name)]
public class WorldSpeedTests(ITestOutputHelper output)
{
    /// <summary>The days a half-year run plays. The War of the Ring's half-year report plays as many (<see cref="WarOfTheRing.WarOfTheRingSpeedTests"/>).</summary>
    internal const int HalfYear = 182;

    private const int BatchRuns = 1000;

    private const int Turns = 8;

    private const int WorldRunsATurn = 20;

    /// <summary>
    /// The target (ticket 02 of milestone 5), which is never loosened without the user. The War of the Ring's check has the
    /// same (<see cref="WarOfTheRing.WarOfTheRingSpeedTests"/>).
    /// </summary>
    internal const double MostTimesTheReference = 50;

    [Fact]
    public void AThousandHalfYearRunsOfTheGeneratedWorldTakeAtMostFiftyTimesTheReferenceBatch()
    {
        var road = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);
        var world = GeneratedWorld.Load(seed: 1, size: 1, HalfYear);
        TimedRuns.LetThemSettle(road, world);

        var (reference, runs) = TimedRuns.InTurns(road, BatchRuns, Turns, WorldRunsATurn, (first, count) => TimedRuns.Play(world, first, count));

        double times = runs * ((double)BatchRuns / WorldRunsATurn) / reference;
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"The reference batch took {(reference / Turns).TotalSeconds:0.000} s of CPU time, and a half-year run of the world {(runs / (Turns * WorldRunsATurn)).TotalMilliseconds:0.0} ms: {BatchRuns} take {times:0.0} times as long."));
        Assert.True(times <= MostTimesTheReference, $"{BatchRuns} half-year runs of the generated world take {times:0.0} times as long as the reference batch, over {MostTimesTheReference}.");
    }
}

/// <summary>The tests that measure time and so run one after another, with none of the suite's others beside them.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public class MeasuredAloneCollection
{
    public const string Name = "Measured alone";
}
