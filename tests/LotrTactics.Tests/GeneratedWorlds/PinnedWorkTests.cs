using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Build;
using Xunit.Abstractions;

namespace LotrTactics.Tests.GeneratedWorlds;

/// <summary>
/// The work one run of the generated world takes, pinned as a golden run pins a chronicle (design §15): the run of seed 1
/// over the first 30 days of the size 1 world of seed 1. The file beside this one holds its work counts, the number of
/// entries in its chronicle and the chronicle's SHA-256, one line each.
/// </summary>
/// <remarks>
/// A change that makes the core faster lowers a count and leaves the chronicle's lines as they were. A change of rules
/// can move any line. Either way, the new file is what the failing test prints, and its diff is read before it is committed.
/// </remarks>
public class PinnedWorkTests(ITestOutputHelper output)
{
    private const int Days = 30;

    private static readonly string PinnedPath = RepoPaths.At("tests", "LotrTactics.Tests", "GeneratedWorlds", "generated-world.seed-1.work.txt");

    [Fact]
    public void ARunOfTheGeneratedWorldTakesThePinnedWork()
    {
        var run = Run.Complete(GeneratedWorld.Load(seed: 1, size: 1, Days), seed: 1);

        string work = Describe(run);
        output.WriteLine(work);
        Assert.Equal(File.ReadAllText(PinnedPath).ReplaceLineEndings("\n"), work);
    }

    /// <summary>Runs share their scenario and its map, so nothing one run works out and leaves there may spare another the count of it.</summary>
    [Fact]
    public void ARunTakesTheSameWorkWhateverOtherRunsOfTheScenarioDidBeforeIt()
    {
        var scenario = GeneratedWorld.Load(seed: 1, size: 1, days: 10);

        var first = Run.Complete(scenario, seed: 1).Work;
        var another = Run.Complete(scenario, seed: 2).Work;

        Assert.NotEqual(first, another);
        Assert.Equal(first, Run.Complete(scenario, seed: 1).Work);
    }

    private static string Describe(Run run)
    {
        string chronicle = string.Concat(run.Chronicle.Entries.Select(e => e.Text + "\n"));
        string[] lines =
        [
            .. WorkCountList.Of(run.Work).Select(c => string.Create(CultureInfo.InvariantCulture, $"{c.Name}: {c.Count}")),
            string.Create(CultureInfo.InvariantCulture, $"Chronicle entries: {run.Chronicle.Entries.Count}"),
            $"Chronicle SHA-256: {Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(chronicle)))}",
        ];
        return string.Join('\n', lines) + "\n";
    }
}
