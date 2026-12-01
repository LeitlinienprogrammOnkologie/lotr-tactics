using LotrTactics.Cli;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The golden run of the milestone-2 scenario with fate placements (design §3, §15). When a change alters this run on
/// purpose, regenerate the golden file with <c>lotr-tactics run data/scenarios/helms-deep.json --seed 1</c> followed by
/// <see cref="FateArgs"/>, redirected into it, and review the difference.
/// </summary>
public class HelmsDeepFateGoldenRunTests
{
    /// <summary>
    /// Fate puts 30 percentage points on the Hornburg being stormed, takes them back on the day the siege begins, before
    /// the anchor rolls, and lowers the Huorns' chance by 50 that day, which is enough to keep the wood away at seed 1. The
    /// last placement comes after help came at dawn, so it costs nothing.
    /// </summary>
    public static readonly string[] FateArgs =
    [
        "--place", "hornburg-stormed:+30",
        "--withdraw", "hornburg-stormed@1",
        "--place", "huorns-gather:-50@1",
        "--place", "dawn-at-the-hornburg:+10@3",
    ];

    private static readonly FateInput[] Fate =
    [
        new Placement("hornburg-stormed", +30, Tick: 0),
        new Withdrawal("hornburg-stormed", Tick: 1),
        new Placement("huorns-gather", -50, Tick: 1),
        new Placement("dawn-at-the-hornburg", +10, Tick: 3),
    ];

    public static string GoldenPath { get; } =
        RepoPaths.At("tests", "LotrTactics.Tests", "GoldenRuns", "helms-deep.seed-1.placements.txt");

    /// <summary>The golden output, with line endings as the command line writes them whatever git did on checkout.</summary>
    private static string GoldenOutput => File.ReadAllText(GoldenPath).ReplaceLineEndings("\n");

    [Fact]
    public void TheGoldenRunWithPlacementsPinsTheChronicleTheArmiesAndFatesAccount()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(["run", HelmsDeep.ScenarioPath, "--seed", "1", .. FateArgs], output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(GoldenOutput, output.ToString());
    }

    [Fact]
    public void ARunWithPlacementsFromCodeGivesTheGoldenChronicleAndKeepsTheHuornsAway()
    {
        var run = Run.Complete(HelmsDeep.Scenario, seed: 1, Fate);

        Assert.Equal(GoldenOutput[..(GoldenOutput.IndexOf("\n\n", StringComparison.Ordinal) + 1)], run.Chronicle.ToText());
        Assert.Contains(run.AnchorRolls, r => r.Anchor == "huorns-gather" && !r.Fired);
        Assert.NotEqual(Run.Complete(HelmsDeep.Scenario, seed: 1).EndedBy, run.EndedBy);
    }
}
