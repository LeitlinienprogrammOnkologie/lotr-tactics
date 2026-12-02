using System.Globalization;
using System.Text.RegularExpressions;
using LotrTactics.Cli;
using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The golden run of the milestone-3 scenario, tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/scenarios/rohan-and-the-ents.json (design §15): the chronicle, the
/// closing army lines and the closing faction lines the command line prints for seed 1. When a change to the engine or the
/// scenario alters it on purpose, regenerate the golden file with
/// <c>lotr-tactics run tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/scenarios/rohan-and-the-ents.json --seed 1</c> (the run's <see cref="GoldenRun.CliArguments"/>,
/// from golden-runs.json) redirected into it (the command line writes UTF-8 when redirected), and review the difference.
/// </summary>
public class RohanAndTheEntsGoldenRunTests
{
    private static GoldenRun Golden { get; } = GoldenRun.Named("rohan-and-the-ents.seed-1.txt");

    [Fact]
    public void TheGoldenRunPinsTheChronicleHowTheArmiesStoodAndWhereEachLedOrSwayedFactionEnded()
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
        var run = Run.Complete(RohanAndTheEnts.Scenario, Golden.Seed);

        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
    }

    [Fact]
    public void ARunFromTheCliChroniclesTheWeekFrom30FebruaryThenHowEachArmyStoodOrEndedThenEachLedOrSwayedFaction()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            using var output = new StringWriter();
            int exit = Program.Run(["run", RohanAndTheEnts.ScenarioPath, "--seed", seed.ToString(CultureInfo.InvariantCulture)], output, TextWriter.Null);
            var run = Run.Complete(RohanAndTheEnts.Scenario, seed);

            Assert.Equal(Program.Success, exit);
            string[] parts = output.ToString().Split("\n\n");
            Assert.Equal(run.Chronicle.ToText(), parts[0] + "\n");
            var lines = parts[0].Split('\n');
            Assert.StartsWith("30 February 3019: ", lines[0], StringComparison.Ordinal);
            Assert.All(lines, line => Assert.Matches(@"^(30 February|[1-7] March) 3019: \S.*\.$", line));
            var ending = Assert.Single(RohanAndTheEnts.Scenario.EndConditions, c => c.Id == run.EndedBy);
            Assert.Matches("^" + Regex.Replace(Regex.Escape(ending.Template.Text), @"\\\{[a-z]+}", ".+") + "$", lines[^1]);
            Assert.Equal(run.FieldedArmies.Count, parts[1].TrimEnd('\n').Split('\n').Length);
            Assert.Equal(
                ["Rohan: ", "Isengard: ", "Fangorn: "],
                parts[2].TrimEnd('\n').Split('\n').Select(line => line[..(line.IndexOf(':', StringComparison.Ordinal) + 2)]));
        }
    }
}
