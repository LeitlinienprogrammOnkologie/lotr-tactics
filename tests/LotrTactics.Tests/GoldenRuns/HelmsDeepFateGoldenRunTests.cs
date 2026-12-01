using LotrTactics.Cli;
using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The golden run of the milestone-2 scenario with fate placements (design §3, §15). Fate puts 30 percentage points on
/// the Hornburg being stormed, takes them back on the day the siege begins, before the anchor rolls, and lowers the
/// Huorns' chance by 50 that day, which is enough to keep the wood away at seed 1. The last placement comes after help
/// came at dawn, so it costs nothing. The run and its inputs are defined in golden-runs.json. When a change alters this
/// run on purpose, regenerate the golden file with <c>lotr-tactics</c> and the run's <see cref="GoldenRun.CliArguments"/>,
/// redirected into it, and review the difference.
/// </summary>
public class HelmsDeepFateGoldenRunTests
{
    internal static GoldenRun Golden { get; } = GoldenRun.Named("helms-deep.seed-1.placements.txt");

    [Fact]
    public void TheGoldenRunWithPlacementsPinsTheChronicleTheArmiesAndFatesAccount()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(Golden.CliArguments, output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(Golden.Output, output.ToString());
    }

    [Fact]
    public void ARunWithPlacementsFromCodeGivesTheGoldenChronicleAndKeepsTheHuornsAway()
    {
        var run = Run.Complete(HelmsDeep.Scenario, Golden.Seed, Golden.Fate);

        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
        Assert.Contains(run.AnchorRolls, r => r.Anchor == "huorns-gather" && !r.Fired);
        Assert.NotEqual(Run.Complete(HelmsDeep.Scenario, Golden.Seed).EndedBy, run.EndedBy);
    }
}
