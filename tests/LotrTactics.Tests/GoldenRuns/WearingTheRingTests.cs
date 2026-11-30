using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Wearing the One Ring in the milestone-1 scenario (design §5): when the Black Riders fall upon Frodo, he may put it
/// on to slip away from them, hidden from their eyes, while its signal tells Mordor where he is.
/// </summary>
public class WearingTheRingTests
{
    private const string Ring = "one-ring";

    private static readonly Scenario Scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    [Fact]
    public void TheRingsStealthBonusExtraDrainAndTheFactionItSignalsAreItemData()
    {
        Assert.Equal(
            new Worn(StealthBonus: 5, ExtraDrain: 5, SignalTo: "mordor"),
            Assert.Single(Scenario.Item(Ring).Effects.OfType<Worn>()));
        Assert.Equal("{date}: {holder} slips {item} onto his finger and fades from sight.", Scenario.Templates.Worn!.Text);
    }

    [Fact]
    public void FrodoPutsTheRingOnWhenTheBlackRidersFallUponHimAndBothHisFactionAndMordorKnowIt()
    {
        int worn = 0;

        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = Run.Complete(Scenario, seed);
            foreach (var use in run.Wearings)
            {
                worn++;
                Assert.Equal((Ring, "frodo"), (use.Item, use.Holder));
                var day = run.Chronicle.Entries.Where(e => e.Tick == use.Tick).ToList();
                int putOn = day.FindIndex(e => e.Text == $"{e.Date}: Frodo slips the One Ring onto his finger and fades from sight.");
                Assert.InRange(putOn, 1, day.Count - 1);
                Assert.Matches("fall upon .*Black Rider|Black Riders? fall upon", day[putOn - 1].Text);
                Assert.Equal(["free-peoples", "mordor"], day[putOn].KnownTo);
            }
        }

        Assert.InRange(worn, 1, 1000);
    }
}
