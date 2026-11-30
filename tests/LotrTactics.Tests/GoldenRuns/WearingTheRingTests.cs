using System.Text.RegularExpressions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Wearing the One Ring in the milestone-1 scenario (design §5, §9): worn, it hides Frodo from ordinary eyes, but its
/// signal goes to Mordor, whose eyes see him better, so it is no help against the Black Riders.
/// </summary>
public class WearingTheRingTests
{
    private const string Ring = "one-ring";

    private static readonly Scenario Scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    [Fact]
    public void TheRingsStealthBonusExtraDrainTheFactionItSignalsAndHowMuchBetterThatFactionSeesItsWearerAreItemData()
    {
        Assert.Equal(
            new Worn(StealthBonus: 5, ExtraDrain: 5, SignalTo: "mordor", SignalledBonus: 5),
            Assert.Single(Scenario.Item(Ring).Effects.OfType<Worn>()));
        Assert.Equal("{date}: {holder} slips {item} onto his finger and fades from sight.", Scenario.Templates.Worn!.Text);
    }

    [Fact]
    public void FrodoDoesNotPutTheRingOnToSlipAwayFromTheBlackRidersSinceMordorSeesItsWearerBetter()
    {
        // Frodo's stealth of 5 with the Ring on, against a rider's perception of 7 and Mordor's bonus of 5, slips away
        // three times in a hundred (0.029): not worth 5 of his will.
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = Run.Complete(Scenario, seed);
            fallenUpon += run.Chronicle.Entries.Count(e => Regex.IsMatch(e.Text, "Black Riders? fall upon Frodo"));
            Assert.Empty(run.Wearings);
        }

        Assert.InRange(fallenUpon, 10, 1000);
    }
}
