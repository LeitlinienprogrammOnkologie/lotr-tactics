using System.Globalization;
using System.Text.RegularExpressions;
using LotrTactics.Cli;
using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The golden run of the milestone-2 scenario, tests/LotrTactics.Tests/Fixtures/helms-deep/scenarios/helms-deep.json (design §15): the chronicle and the closing
/// army lines the command line prints for seed 1. When a change to the engine or the scenario alters it on purpose,
/// regenerate the golden file with <c>lotr-tactics run tests/LotrTactics.Tests/Fixtures/helms-deep/scenarios/helms-deep.json --seed 1</c> (the run's
/// <see cref="GoldenRun.CliArguments"/>, from golden-runs.json) redirected into it (the command line writes UTF-8 when
/// redirected), and review the difference.
/// </summary>
public class HelmsDeepGoldenRunTests
{
    private static GoldenRun Golden { get; } = GoldenRun.Named("helms-deep.seed-1.txt");

    [Fact]
    public void TheGoldenRunPinsTheChronicleAndHowTheArmiesStoodAtTheEnd()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(Golden.CliArguments, output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(Golden.Output, output.ToString());
    }

    [Fact]
    public void ARunFromCodeGivesTheGoldenChronicle()
    {
        var run = Run.Complete(HelmsDeep.Scenario, Golden.Seed);

        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
    }

    [Fact]
    public void ARunFromTheCliChroniclesTheWarFrom2MarchToTheClosingEntryOfItsEndingThenHowEachArmyItFieldedStoodOrEnded()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            using var output = new StringWriter();
            int exit = Program.Run(["run", HelmsDeep.ScenarioPath, "--seed", seed.ToString(CultureInfo.InvariantCulture)], output, TextWriter.Null);
            var run = Run.Complete(HelmsDeep.Scenario, seed);

            Assert.Equal(Program.Success, exit);
            string[] parts = output.ToString().Split("\n\n");
            Assert.Equal(run.Chronicle.ToText(), parts[0] + "\n");
            var lines = parts[0].Split('\n');
            Assert.StartsWith("2 March 3019: ", lines[0], StringComparison.Ordinal);
            Assert.All(lines, line => Assert.Matches(@"^[2-7] March 3019: \S.*\.$", line));
            var ending = Assert.Single(HelmsDeep.Scenario.EndConditions, c => c.Id == run.EndedBy);
            Assert.Matches("^" + Regex.Replace(Regex.Escape(ending.Template.Text), @"\\\{[a-z]+}", ".+") + "$", lines[^1]);
            Assert.Equal(run.FieldedArmies.Count, parts[1].TrimEnd('\n').Split('\n').Length);
        }
    }
}
