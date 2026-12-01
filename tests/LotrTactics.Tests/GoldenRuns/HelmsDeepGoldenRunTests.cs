using System.Globalization;
using System.Text.RegularExpressions;
using LotrTactics.Cli;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The golden run of the milestone-2 scenario, data/scenarios/helms-deep.json (design §15): the chronicle and the closing
/// army lines the command line prints for seed 1. When a change to the engine or the scenario alters it on purpose,
/// regenerate the golden file with <c>lotr-tactics run data/scenarios/helms-deep.json --seed 1</c> redirected into it
/// (the command line writes UTF-8 when redirected), and review the difference.
/// </summary>
public class HelmsDeepGoldenRunTests
{
    public static string GoldenPath { get; } = RepoPaths.At("tests", "LotrTactics.Tests", "GoldenRuns", "helms-deep.seed-1.txt");

    /// <summary>The golden output, with line endings as the command line writes them whatever git did on checkout.</summary>
    private static string GoldenOutput => File.ReadAllText(GoldenPath).ReplaceLineEndings("\n");

    [Fact]
    public void TheGoldenRunPinsTheChronicleAndHowTheArmiesStoodAtTheEnd()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(["run", HelmsDeep.ScenarioPath, "--seed", "1"], output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        Assert.Equal(GoldenOutput, output.ToString());
    }

    [Fact]
    public void ARunFromCodeGivesTheGoldenChronicle()
    {
        var run = Run.Complete(HelmsDeep.Scenario, seed: 1);

        Assert.Equal(GoldenOutput[..(GoldenOutput.IndexOf("\n\n", StringComparison.Ordinal) + 1)], run.Chronicle.ToText());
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
