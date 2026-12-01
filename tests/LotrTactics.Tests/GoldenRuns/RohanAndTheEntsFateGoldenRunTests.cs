using LotrTactics.Cli;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The golden run of the milestone-3 scenario with fate placements (design §3, §15). At seed 1 Gandalf's healing of
/// Théoden misses and the Hornburg falls on 4 March, the day the Entmoot at last brings Fangorn into the war. Fate raises
/// the healing to certain, puts 30 points on the Entmoot turning away and takes them back on 1 March before it rolls,
/// lowers the Huorns by 50 on 2 March, which keeps the wood away when they roll on 5 March, and raises the Ents' march on
/// 6 March, the day after it rolled, which costs nothing. So the king rides and help comes at dawn, the Ents break
/// Isengard on 5 March, but no wood swallows the host, and the siege runs on to the date cap. The run and its inputs are
/// defined in golden-runs.json. When a change alters this run on purpose, regenerate the golden file with
/// <c>lotr-tactics</c> and the run's <see cref="GoldenRun.CliArguments"/>, redirected into it, and review the difference.
/// </summary>
public class RohanAndTheEntsFateGoldenRunTests
{
    private static GoldenRun Golden { get; } = GoldenRun.Named("rohan-and-the-ents.seed-1.placements.txt");

    [Fact]
    public void TheGoldenRunWithPlacementsPinsTheChronicleTheArmiesTheFactionsAndFatesAccount()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(Golden.CliArguments, output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(Golden.Output, output.ToString());
    }

    [Fact]
    public void ARunWithPlacementsFromCodeGivesTheGoldenChronicleAndTurnsTheFallOfTheHornburgIntoAStandingSiege()
    {
        var run = Run.Complete(RohanAndTheEnts.Scenario, Golden.Seed, Golden.Fate);
        var asItStands = Run.Complete(RohanAndTheEnts.Scenario, Golden.Seed);

        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
        Assert.Equal(
            [new Placement("gandalf-heals-theoden", +10, 0), new Placement("entmoot-turns-away", +30, 0), new Withdrawal("entmoot-turns-away", 1), new Placement("huorns-gather", -50, 2), new Placement("ents-march", +10, 6)],
            Golden.Fate);
        Assert.Contains(asItStands.AnchorRolls, r => r.Anchor == "gandalf-heals-theoden" && !r.Fired);
        Assert.Contains(run.AnchorRolls, r => r.Anchor == "gandalf-heals-theoden" && r.Fired);
        Assert.Contains(run.AnchorRolls, r => r.Anchor == "huorns-gather" && !r.Fired);
        Assert.Equal(("hornburg-falls", "out-of-time"), (asItStands.EndedBy, run.EndedBy));
    }
}
