using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The One Ring in the milestone-1 scenario: plain scenario data, an item held by Frodo with no effects yet (ADR-0005).
/// If the Black Riders overcome its holder, they take it, and the run ends with the Ring lost to the enemy (design §14).
/// </summary>
public class OneRingTests
{
    private const string Ring = "one-ring";

    private static readonly Scenario Scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    [Fact]
    public void TheOneRingIsAnItemHeldByFrodoWithNoEffectsYet()
    {
        var ring = Assert.Single(Scenario.Items);

        Assert.Equal((Ring, "the One Ring", "frodo"), (ring.Id, ring.Name, ring.Holder));
        Assert.Empty(ring.Effects);
    }

    [Fact]
    public void TheRunEndsOnTheDayTheBlackRidersTakeTheRing()
    {
        var lost = Assert.Single(Scenario.EndConditions.OfType<HeldByEndCondition>());
        Assert.Equal((Ring, Side.Evil), (lost.Item, lost.Side));
        int taken = 0;

        for (ulong seed = 1; seed <= 300; seed++)
        {
            var run = Run.Complete(Scenario, seed);
            if (run.ItemTransfers.FirstOrDefault(t => t.Item == Ring) is not { } transfer)
            {
                Assert.NotEqual(lost.Id, run.EndedBy);
                continue;
            }

            taken++;
            Assert.Equal(("frodo", Side.Evil), (transfer.From, run.SideOf(transfer.To)));
            Assert.Equal((lost.Id, transfer.Tick), (run.EndedBy, run.Tick));
            Assert.Equal(
                $"{run.Chronicle.Entries[^1].Date}: {Scenario.Character(transfer.To).Name} rides off with the One Ring, which is lost to the Enemy, and this stretch of the chronicle closes.",
                run.Chronicle.Entries[^1].Text);
            Assert.Contains(
                $"{run.Chronicle.Entries[^1].Date}: {Scenario.Character(transfer.To).Name} takes the One Ring from Frodo.",
                run.Chronicle.Entries.Select(e => e.Text));
        }

        Assert.InRange(taken, 1, 299);
    }
}
