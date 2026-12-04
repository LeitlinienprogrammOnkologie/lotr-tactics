using System.Text.Json.Nodes;
using LotrTactics.Cli;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.InventedWorld.EmberWar;

namespace LotrTactics.Tests.InventedWorld;

/// <summary>
/// Fate in the invented world (design §3, ADR-0010, spec "Rules"): its points are priced by the odds, and it has one hinge, the
/// smoke the Kindler may send down on the Vell guard at Scorchgate, which costs them morale. It rolls on the eighth day of the
/// war, tick 7, if there's fighting there, as there nearly always is. So points placed by tick 2 count as early, and later ones
/// up to tick 7 as they are. Its other anchors are certain, and three of them say which anchor they follow.
/// </summary>
public class EmberWarFateTests
{
    private const string Smoke = "the-smoke-at-scorchgate";

    /// <summary>
    /// The golden run with placements: a point against taken back the same day, a point for that stands early, and one that
    /// doesn't. When a change alters it on purpose, regenerate its file with <c>lotr-tactics</c> and the run's
    /// <see cref="GoldenRun.CliArguments"/>, and review the difference.
    /// </summary>
    private static GoldenRun Golden { get; } = GoldenRun.Named("the-ember-war.seed-1.placements.txt");

    [Fact]
    public void TheEmberWarPricesFatesPointsByTheOddsAndTheSmokeIsItsOneHinge()
    {
        Assert.Equal(new FateRules(Budget: 12, new OddsPrice(PerPoint: 2, Limit: 4, EarlyDays: 5, EarlyFactor: 1.5, WithdrawalReturns: 0.5m)), Scenario.Fate);
        Assert.Equal([(Smoke, 0.5, "a fire song of the horde")], Scenario.Anchors.Where(a => a.Hinge).Select(a => (a.Id, a.Probability, a.Source)));
        Assert.All(Scenario.Anchors.Where(a => !a.Hinge), a => Assert.Equal(1, a.Probability));
    }

    [Fact]
    public void AtTheGoldenRunsSeedNoSmokeRisesUnlessFateHelpsItSoTheWarIsTheOneItWouldBeWithoutTheHinge()
    {
        var run = Play();
        var without = Run.Complete(Scenario with { Anchors = [.. Scenario.Anchors.Where(a => a.Id != Smoke)] }, seed: 1);

        Assert.Equal((7, false), run.AnchorRolls.Where(r => r.Anchor == Smoke).Select(r => (r.Tick, r.Fired)).Single());
        Assert.Equal(without.Chronicle.ToText(), run.Chronicle.ToText());
    }

    /// <summary>
    /// The early point counts one and a half times and the late one once: odds of 2 to the power of 2.5 to 1. The web's
    /// golden-run check plays the same inputs in WebAssembly and compares the chronicle and the probability with these.
    /// </summary>
    [Fact]
    public void TwoPointsOnTheSmokeRaiseItAndTheVellGuardBreak()
    {
        var run = Run.Complete(Scenario, Golden.Seed, Golden.Fate);

        var roll = run.AnchorRolls.Single(r => r.Anchor == Smoke);
        Assert.Equal((7, true, 0.84978), (roll.Tick, roll.Fired, Math.Round(roll.Probability, 5)));
        Assert.Equal([(Smoke, roll.Probability)], Golden.RolledAt);
        Assert.Equal([PlacementState.Refunded, PlacementState.Spent, PlacementState.Spent], run.Fate.Placements.Select(p => p.State));
        Assert.Equal(("vell-guard", "scorchgate", 8), run.BrokenArmies.Select(b => (b.Army, b.Place, b.Tick)).First());
        Assert.NotEqual("crown-wins", run.EndedBy);
        Assert.Equal(Golden.Chronicle, run.Chronicle.ToText());
    }

    /// <summary>
    /// Fate's reach (design §3, §15) with one point on the smoke: how often the Crown wins the war within its first twenty
    /// days, as it does in 44% of runs without Fate. A point placed on the first day counts as early when the smoke rolls,
    /// and one placed on that day doesn't, so it moves that share less: the two ranges meet but don't overlap.
    /// </summary>
    [Fact]
    public void APointForTheSmokeLowersHowOftenTheCrownWinsAndOneAgainstItRaisesThatAndEarlyOnesMoveItFurther()
    {
        var crownWins = new FateReach(Scenario, run => run.EndedBy == "crown-wins", settled: run => run.Tick >= 20);

        var earlyFor = crownWins.With(new Placement(Smoke, +1, Tick: 0));
        var lateFor = crownWins.With(new Placement(Smoke, +1, Tick: 7));
        var lateAgainst = crownWins.With(new Placement(Smoke, -1, Tick: 7));
        var earlyAgainst = crownWins.With(new Placement(Smoke, -1, Tick: 0));

        Assert.All(earlyFor, s => Assert.InRange(s.Without, 0.38, 0.50));
        Assert.All(earlyFor, s => Assert.InRange(s.Shift, -0.23, -0.15));
        Assert.All(lateFor, s => Assert.InRange(s.Shift, -0.15, -0.08));
        Assert.All(lateAgainst, s => Assert.InRange(s.Shift, 0.08, 0.15));
        Assert.All(earlyAgainst, s => Assert.InRange(s.Shift, 0.15, 0.23));
    }

    /// <summary>
    /// What Fate's panel reads on tick 4 of the golden run, once the late point is placed: the odds are 4 to 1, and 8 to 1 once
    /// both points count as early. Withdrawing would return that day's point and lose the other. The web's golden-run check
    /// compares the same with what the browser's exports say, where Fate's inputs are made live.
    /// </summary>
    [Fact]
    public void TheGoldenRunsSnapshotTellsFatesPanelOfTheHingeOfWhatFollowsAnotherAnchorAndOfThePrice()
    {
        var run = Run.Start(Scenario, Golden.Seed, Golden.Fate);
        run.SimulateTicks((int)Golden.Snapshot!["tick"]!);

        var snapshot = JsonNode.Parse(RunJson.Write(run.Snapshot()))!;

        Assert.True(JsonNode.DeepEquals(Golden.Snapshot["fate"], snapshot["fate"]), $"Fate is {snapshot["fate"]}.");
        Assert.All(Golden.Snapshot["anchors"]!.AsArray(), expected =>
        {
            var actual = snapshot["anchors"]!.AsArray().Single(a => (string?)a!["id"] == (string?)expected!["id"]);
            Assert.True(JsonNode.DeepEquals(expected, actual), $"The anchor is {actual}.");
        });
    }

    /// <summary>
    /// Three points placed on the first day and one on the third are withdrawn on the fourth: half of the four comes back.
    /// On the fifth, one for the smoke is withdrawn and comes back, since it's the same day.
    /// </summary>
    [Fact]
    public void TakingPointsBackFromTheSmokeCostsHalfOfThemAfterTheDayTheyWerePlacedAndTheAccountSaysWhatWasLost()
    {
        string output = Output(
            "run", Golden.ScenarioPath,
            "--place", $"{Smoke}:-3@0", "--place", $"{Smoke}:-1@2", "--withdraw", $"{Smoke}@3",
            "--place", $"{Smoke}:+1@4", "--withdraw", $"{Smoke}@4");

        Assert.Equal(
            """
            Fate points: budget 12, spent 0, refunded 3, lost 2, locked 0, unused 10.
            the-smoke-at-scorchgate:-3@0 refunded 1 and lost 2 on 4 Sowing 412 (tick 3).
            the-smoke-at-scorchgate:-1@2 refunded 1 on 4 Sowing 412 (tick 3).
            the-smoke-at-scorchgate:+1@4 refunded 1 on 5 Sowing 412 (tick 4).

            """.ReplaceLineEndings("\n"),
            output[output.IndexOf("Fate points:", StringComparison.Ordinal)..]);
        Assert.StartsWith(Play().Chronicle.ToText(), output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGoldenRunWithPlacementsPinsTheChronicleAndFatesAccount() => Assert.Equal(Golden.Output, Output(Golden.CliArguments));

    private static string Output(params string[] arguments)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        int exit = Program.Run(arguments, output, error);

        Assert.Equal((Program.Success, ""), (exit, error.ToString()));
        return output.ToString();
    }
}
