using LotrTactics.Cli;
using LotrTactics.Tests.Domination;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// <c>run</c>'s chronicle names the dominator of a character who goes free, as it names the captors of one who escapes
/// (spec "Domination"), and the entry is in the views of the freed character's faction and the dominator's. The scenario
/// is a <see cref="DominationScenario"/>, where the counsellor of the horde, who holds the king of the realm, sets out for
/// Coldwell on the first day.
/// </summary>
public sealed class DominationChronicleTests : IDisposable
{
    private const string Freed = "23 September 3018: The king is freed from the hold of The counsellor.\n";

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("lotr-tactics-cli-test-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void TheChronicleNamesTheDominatorOfACharacterWhoGoesFree()
    {
        var (exit, output, error) = Invoke("run", Write());

        Assert.Equal((Program.Success, ""), (exit, error));
        Assert.Contains(Freed, output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(DominationScenario.Realm, true)]
    [InlineData(DominationScenario.Horde, true)]
    [InlineData(DominationScenario.Woods, false)]
    public void TheFreedCharactersFactionAndTheDominatorsKnowOfIt(string faction, bool knows)
    {
        var (_, output, _) = Invoke("run", Write(), "--faction", faction);

        Assert.Equal(knows, output.Contains(Freed, StringComparison.Ordinal));
    }

    /// <summary>Writes the scenario, with the counsellor making for Coldwell, beside the travel map, and returns its path.</summary>
    private string Write()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "map.json"), TestScenario.TravelMap);
        string path = Path.Combine(_directory.FullName, "scenario.json");
        File.WriteAllText(path, DominationScenario.WithGoal(DominationScenario.Json(), "counsellor", "coldwell"));
        return path;
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
