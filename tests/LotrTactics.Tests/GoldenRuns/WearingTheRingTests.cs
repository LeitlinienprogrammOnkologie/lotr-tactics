using System.Text.RegularExpressions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Wearing the One Ring in the milestone-1 scenario (design §5, §9): worn, it hides Frodo from ordinary eyes, but its
/// signal goes to Mordor, whose eyes see him better, so it is little help against the Black Riders.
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
    public void FallenUponByRidersFrodoMayPutTheRingOnButSinceMordorSeesItsWearerBetterItSeldomSavesHim()
    {
        // Worn, Frodo's stealth of 7 loses Mordor's 5 against a rider's perception of 6 or 7, so he slips away about one
        // time in ten. While his will is high, even that is worth 5 of it, since a hobbit can hardly fight free of a rider.
        int worn = 0;
        int stillFree = 0;

        for (ulong seed = 1; seed <= 200; seed++)
        {
            var run = Run.Complete(Scenario, seed);
            foreach (var wearing in run.Wearings.Where(w => w.Holder == "frodo"))
            {
                Assert.Equal(Ring, wearing.Item);
                Assert.Contains(run.Chronicle.Entries, e => e.Tick == wearing.Tick && Regex.IsMatch(e.Text, "(riders|Riders) fall upon Frodo|Frodo and his companions fall upon"));
                worn++;
                stillFree += run.StateChanges.Any(c => c.Character == "frodo" && c.Tick == wearing.Tick) ? 0 : 1;
            }
        }

        Assert.InRange(worn, 5, 1000);
        Assert.True(stillFree * 4 < worn, $"Frodo stayed free in {stillFree} of the {worn} times he put the Ring on.");
    }
}
