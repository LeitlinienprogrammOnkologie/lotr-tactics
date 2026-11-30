using System.Globalization;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The One Ring in the milestone-1 scenario: plain scenario data, an item held by Frodo (ADR-0005). It drains its
/// holder's will each day, and a holder whose will runs out claims it, turning to the enemy. If the Black Riders
/// overcome its holder, they take it, and the run ends with the Ring lost to the enemy (design §14). It lures those near
/// it, but in this milestone the lure should rarely win.
/// </summary>
public class OneRingTests
{
    private const string Ring = "one-ring";

    private static readonly Scenario Scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    [Fact]
    public void TheOneRingIsAnItemHeldByFrodoThatDrainsItsHolderAndClaimsThemWhenTheirWillRunsOut()
    {
        var ring = Assert.Single(Scenario.Items);

        Assert.Equal((Ring, "the One Ring", "frodo"), (ring.Id, ring.Name, ring.Holder));
        Assert.Equal([new Drain(PerDay: 0.5), new Claim(WillAtMost: 0)], ring.Effects.Where(e => e is Drain or Claim));
    }

    [Fact]
    public void AtTheScenariosRateTheRingClaimsNoOneWithinTheMilestonesSpan()
    {
        // Every run ends by the date end condition at the latest, so the Ring drains on at most that many days and one.
        var drain = Assert.Single(Scenario.Item(Ring).Effects.OfType<Drain>());
        int lastTick = 0;
        for (var date = Scenario.Start; date < Scenario.EndConditions.OfType<DateEndCondition>().Single().Date; date = Scenario.Calendar.NextDay(date))
        {
            lastTick++;
        }

        Assert.True(drain.PerDay * (lastTick + 1) < Scenario.Character("frodo").Pools.Will);

        for (ulong seed = 1; seed <= 300; seed++)
        {
            var run = Run.Complete(Scenario, seed);

            Assert.Empty(run.Claims);
            Assert.DoesNotContain(run.StateChanges, c => c.To == CharacterState.Corrupted);
            Assert.True(run.PoolsOf(run.HolderOf(Ring)).Will > 0);
        }
    }

    [Fact]
    public void WithAFastDrainFrodosWillFailsHeClaimsTheRingAndItIsLostToTheEnemy()
    {
        // A drain of 25 a day spends Frodo's will of 100 on the fourth day, 26 September, before he can reach Bree, unless
        // the riders take the Ring first.
        var fast = FastDrain(perDay: 25);
        int claimed = 0;

        for (ulong seed = 1; seed <= 50; seed++)
        {
            var run = Run.Complete(fast, seed);
            if (run.ItemTransfers.Count > 0 || run.EndedBy != "ring-lost")
            {
                Assert.Empty(run.Claims);
                continue;
            }

            claimed++;
            Assert.Equal([new ItemClaim(3, Ring, "frodo")], run.Claims);
            Assert.Equal((CharacterState.Corrupted, Side.Evil), (run.StateOf("frodo"), run.SideOf("frodo")));
            Assert.Equal(3, run.Tick);
            Assert.Equal(
                [
                    "26 September 3018: The will of Frodo is spent, and Frodo turns against old friends.",
                    "26 September 3018: Frodo claims the One Ring as his own and will not part with it.",
                    "26 September 3018: Frodo rides off with the One Ring, which is lost to the Enemy, and this stretch of the chronicle closes.",
                ],
                run.Chronicle.Entries.TakeLast(3).Select(e => e.Text));
        }

        Assert.InRange(claimed, 1, 50);
    }

    [Fact]
    public void TheRingLuresThoseNearItButWithTheScenariosValuesNoOneTriesToTakeIt()
    {
        var lure = Assert.Single(Scenario.Item(Ring).Effects.OfType<Lure>());
        Assert.Equal(new Lure(Strength: 4, Range: 1), lure);

        for (ulong seed = 1; seed <= 300; seed++)
        {
            var run = Run.Complete(Scenario, seed);

            Assert.Empty(run.LureAttempts);
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("tries to take", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void WithALowWillSamTriesToTakeTheRingFromFrodoOnTheFirstDay()
    {
        // Sam has no goals of his own to keep faith with, so any pull wins.
        var weak = Copy(("{ \"id\": \"sam\", \"name\": \"Sam\" }", "{ \"id\": \"sam\", \"name\": \"Sam\", \"pools\": { \"will\": 40 } }"));

        var run = Run.Start(weak, seed: 1);
        Assert.Equal([new AcquireItemGoal(Ring, Weight: 2.4)], run.LureGoalsOf("sam"));
        run.Step();

        var attempt = Assert.Single(run.LureAttempts);
        Assert.Equal((0, Ring, "sam", "frodo"), (attempt.Tick, attempt.Item, attempt.Character, attempt.Holder));
        Assert.Contains("23 September 3018: Sam, in the grip of the One Ring, tries to take it from Frodo.", run.Chronicle.Entries.Select(e => e.Text));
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

    /// <summary>The milestone scenario with the Ring draining <paramref name="perDay"/>, loaded from a copy of its file.</summary>
    private static Scenario FastDrain(double perDay)
    {
        string drain = Assert.Single(Scenario.Item(Ring).Effects.OfType<Drain>()).PerDay.ToString(CultureInfo.InvariantCulture);
        return Copy(($"\"perDay\": {drain}", $"\"perDay\": {perDay.ToString(CultureInfo.InvariantCulture)}"));
    }

    /// <summary>The milestone scenario with each of <paramref name="changes"/> made, loaded from a copy of its file.</summary>
    private static Scenario Copy(params (string From, string To)[] changes)
    {
        string json = File.ReadAllText(RoadToRivendellTests.ScenarioPath);
        foreach (var (from, to) in changes.Concat(
        [
            ("\"../calendars/shire-reckoning.json\"", $"\"{TestScenario.ShireCalendar}\""),
            ("\"../maps/road-to-rivendell.json\"", "\"map.json\""),
        ]))
        {
            Assert.Contains(from, json, StringComparison.Ordinal);
            json = json.Replace(from, to, StringComparison.Ordinal);
        }

        return TestScenario.Load(json, File.ReadAllText(RepoPaths.At("data", "maps", "road-to-rivendell.json")));
    }
}
