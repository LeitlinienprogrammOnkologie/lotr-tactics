using LotrTactics.Core.Batches;
using LotrTactics.Core.Factions;

namespace LotrTactics.Tests.Batches;

/// <summary>The batch report as the CLI prints it: a table of the anchors, then a table of the endings.</summary>
public class BatchReportTests
{
    [Fact]
    public void TheReportListsEachAnchorsRollsAndFiringsAndEachEndingsRunsWithTheirShareOfTheBatch()
    {
        var report = new BatchReport(
            "Test scenario",
            new SeedRange(First: 1, Count: 1000),
            [
                new AnchorTally("meeting", "The walker meets the loner", Rolled: 1000, Fired: 853),
                new AnchorTally("parting", "The friend goes on alone", Rolled: 412, Fired: 0),
                new AnchorTally("omen", "An omen", Rolled: 0, Fired: 0),
            ],
            [
                new EndingTally("reached", Runs: 853, FirstSeed: 2),
                new EndingTally("deadline", Runs: 147, FirstSeed: 1),
                new EndingTally("lost", Runs: 0, FirstSeed: null),
            ]);

        Assert.Equal(
            """
            Test scenario: 1000 runs, seeds 1 to 1000

            Anchor    Rolled          Fired         Name
            meeting   1000 (100.0%)   853 (85.3%)   The walker meets the loner
            parting   412 (41.2%)     0 (0.0%)      The friend goes on alone
            omen      0 (0.0%)        0 (0.0%)      An omen

            Ending     Runs          First seed
            reached    853 (85.3%)   2
            deadline   147 (14.7%)   1
            lost       0 (0.0%)

            """.ReplaceLineEndings("\n"),
            report.ToText());
    }

    [Fact]
    public void AReportOfAScenarioWithArmiesListsThePlacesCapturedAndTheArmiesBrokenAfterTheEndings()
    {
        var report = new BatchReport(
            "Test scenario",
            new SeedRange(First: 1, Count: 1000),
            [],
            [new EndingTally("fallen", Runs: 412, FirstSeed: 3), new EndingTally("deadline", Runs: 588, FirstSeed: 1)])
        {
            Captures =
            [
                new PlaceCaptureTally("gate", "The Gate", Runs: 412, FirstSeed: 3),
                new PlaceCaptureTally("ford", "The Ford", Runs: 1000, FirstSeed: 1),
                new PlaceCaptureTally("hill", "The Hill", Runs: 0, FirstSeed: null),
            ],
            BrokenArmies =
            [
                new BrokenArmyTally("garrison", "The garrison", Runs: 412, FirstSeed: 3),
                new BrokenArmyTally("host", "The host", Runs: 75, FirstSeed: 18) { Removed = 60 },
            ],
        };

        Assert.Equal(
            """
            Test scenario: 1000 runs, seeds 1 to 1000

            Anchor   Rolled   Fired   Name

            Ending     Runs          First seed
            fallen     412 (41.2%)   3
            deadline   588 (58.8%)   1

            Place   Captured        First seed   Name
            gate    412 (41.2%)     3            The Gate
            ford    1000 (100.0%)   1            The Ford
            hill    0 (0.0%)                     The Hill

            Army       Broken        Removed     First seed   Name
            garrison   412 (41.2%)   0 (0.0%)    3            The garrison
            host       75 (7.5%)     60 (6.0%)   18           The host

            """.ReplaceLineEndings("\n"),
            report.ToText());
    }

    [Fact]
    public void AReportOfAScenarioWithVerdictsListsThemAfterTheEndingsWhoseLastRowIsTheRunsStoppedAtTheirVerdict()
    {
        var report = new BatchReport(
            "Test scenario",
            new SeedRange(First: 1, Count: 1000),
            [],
            [new EndingTally("deadline", Runs: 60, FirstSeed: 18), new EndingTally("west-wins", Runs: 15, FirstSeed: 44)])
        {
            Stopped = new StoppedTally(Runs: 925, FirstSeed: 1),
            Verdicts =
            [
                new VerdictTally("lamp-sunk", new Side("west", "the West"), Runs: 925, FirstSeed: 1),
                new VerdictTally("lamp-lit", new Side("horde", "the Horde"), Runs: 0, FirstSeed: null),
                new VerdictTally("west-wins", new Side("west", "the West"), Runs: 15, FirstSeed: 44),
                new VerdictTally(Verdict: null, Side: null, Runs: 60, FirstSeed: 18),
            ],
            BrokenArmies = [new BrokenArmyTally("host", "The host", Runs: 75, FirstSeed: 18)],
        };

        Assert.Equal(
            """
            Test scenario: 1000 runs, seeds 1 to 1000

            Anchor   Rolled   Fired   Name

            Ending                   Runs          First seed
            deadline                 60 (6.0%)     18
            west-wins                15 (1.5%)     44
            stopped at its verdict   925 (92.5%)   1

            Verdict     Runs          First seed   Side
            lamp-sunk   925 (92.5%)   1            the West
            lamp-lit    0 (0.0%)                   the Horde
            west-wins   15 (1.5%)     44           the West
            none        60 (6.0%)     18

            Army   Broken      Removed    First seed   Name
            host   75 (7.5%)   0 (0.0%)   18           The host

            """.ReplaceLineEndings("\n"),
            report.ToText());
    }

    [Theory]
    [InlineData(1UL, 1000,"Test scenario: 1000 runs, seeds 1 to 1000")]
    [InlineData(5001UL, 3, "Test scenario: 3 runs, seeds 5001 to 5003")]
    [InlineData(5UL, 1, "Test scenario: 1 run, seed 5")]
    public void TheReportOpensWithTheScenarioAndTheSeeds(ulong first, int count, string opening)
    {
        var report = new BatchReport("Test scenario", new SeedRange(first, count), [], []);

        Assert.Equal(opening, report.ToText().Split('\n')[0]);
    }
}
