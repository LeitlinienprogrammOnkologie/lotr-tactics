using System.Globalization;
using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Incidents;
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
    public void AtTheScenariosRateTheRingClaimsNoOneWithinTheMilestonesSpanUnlessTheNineOvertakeFrodoAtTheFord()
    {
        // Every run ends by the date end condition at the latest, so the Ring drains on at most that many days and one.
        // Even with the wound from Weathertop, that leaves Frodo will to spare; only the Nine's command at the Ford, on
        // top of both, spends it.
        var drain = Assert.Single(Scenario.Item(Ring).Effects.OfType<Drain>());
        int lastTick = 0;
        for (var date = Scenario.Start; date < Scenario.EndConditions.OfType<DateEndCondition>().Single().Date; date = Scenario.Calendar.NextDay(date))
        {
            lastTick++;
        }

        double wound = WillTakenBy("weathertop");
        double command = WillTakenBy("the-nine-at-the-ford");
        double will = Scenario.Character("frodo").Pools.Will;
        Assert.True((drain.PerDay * (lastTick + 1)) + wound < will);
        Assert.True(wound + command >= will);

        int overtaken = 0;
        for (ulong seed = 1; seed <= 300; seed++)
        {
            var run = Run.Complete(Scenario, seed);

            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == "the-nine-at-the-ford" && r.Fired) is { } nine)
            {
                overtaken++;
                Assert.Equal([new ItemClaim(nine.Tick, Ring, "frodo")], run.Claims);
                continue;
            }

            Assert.Empty(run.Claims);
            Assert.DoesNotContain(run.StateChanges, c => c.To == CharacterState.Corrupted);
            Assert.True(run.PoolsOf(run.HolderOf(Ring)).Will > 0);
        }

        Assert.InRange(overtaken, 1, 299);
    }

    [Fact]
    public void WithAFastDrainFrodosWillFailsHeClaimsTheRingAndItIsLostToTheEnemy()
    {
        // A drain of 25 a day spends Frodo's will of 85 on the fourth day, 26 September, long before he can reach
        // Rivendell, unless the riders take the Ring first.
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
            Assert.Equal((CharacterState.Corrupted, TestSides.Evil), (run.StateOf("frodo"), run.SideOf("frodo")));
            Assert.Equal(3, run.Tick);
            Assert.Equal(
                [
                    "26 September 3018: The will of Frodo is spent, and Frodo turns against old friends.",
                    "26 September 3018: Frodo claims the One Ring as his own and will not part with it.",
                    "26 September 3018: Frodo now holds the One Ring for the Enemy. The Ring is lost, and this stretch of the chronicle closes.",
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
        // With a will of 40, the Ring pulls on Sam with 4 x 0.6 = 2.4, and his prowess of 4 against Frodo's 3 gives him a
        // 0.62 chance of taking it: 1.5 in all, more than his one goal of reaching Rivendell is worth to him.
        var weak = Scenario with
        {
            Characters = [.. Scenario.Characters.Select(c => c.Id == "sam" ? c with { Pools = c.Pools with { Will = 40 } } : c)],
        };

        var run = Run.Start(weak, seed: 1);
        Assert.Equal([new AcquireItemGoal(Ring, Weight: 2.4)], run.LureGoalsOf("sam"));
        run.SimulateTick();

        var attempt = Assert.Single(run.LureAttempts);
        Assert.Equal((0, Ring, "sam", "frodo"), (attempt.Tick, attempt.Item, attempt.Character, attempt.Holder));
        Assert.Contains("23 September 3018: Sam, in the grip of the One Ring, tries to take it from Frodo.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void TheRunEndsOnTheDayTheBlackRidersTakeTheRing()
    {
        var lost = Assert.Single(Scenario.EndConditions.OfType<HeldByEndCondition>());
        Assert.Equal((Ring, TestSides.Evil), (lost.Item, lost.Side));
        int taken = 0;

        for (ulong seed = 1; seed <= 300; seed++)
        {
            var run = Run.Complete(Scenario, seed);
            if (run.ItemTransfers.FirstOrDefault(t => t.Item == Ring) is not { } transfer)
            {
                // Without being taken, the Ring is lost only if Frodo's will fails and he claims it.
                Assert.True(run.EndedBy != lost.Id || run.Claims.SingleOrDefault()?.Tick == run.Tick);
                continue;
            }

            taken++;
            Assert.Equal(("frodo", TestSides.Evil), (transfer.From, run.SideOf(transfer.To)));
            Assert.Equal((lost.Id, transfer.Tick), (run.EndedBy, run.Tick));
            Assert.Equal(
                $"{run.Chronicle.Entries[^1].Date}: {Scenario.Character(transfer.To).Name} now holds the One Ring for the Enemy. The Ring is lost, and this stretch of the chronicle closes.",
                run.Chronicle.Entries[^1].Text);
            Assert.Contains(
                $"{run.Chronicle.Entries[^1].Date}: {Scenario.Character(transfer.To).Name} takes the One Ring from Frodo.",
                run.Chronicle.Entries.Select(e => e.Text));
        }

        Assert.InRange(taken, 1, 299);
    }

    /// <summary>How much will an anchor's effect takes from Frodo, as a positive number.</summary>
    private static double WillTakenBy(string anchor) =>
        -Assert.Single(Assert.Single(Scenario.Anchors, a => a.Id == anchor).Effects.OfType<AdjustPool>(), a => a.Character == "frodo").By;

    /// <summary>The milestone scenario with the Ring draining <paramref name="perDay"/>, loaded from a copy of its file.</summary>
    private static Scenario FastDrain(double perDay)
    {
        string drain = Assert.Single(Scenario.Item(Ring).Effects.OfType<Drain>()).PerDay.ToString(CultureInfo.InvariantCulture);
        return Copy(($"\"perDay\": {drain}", $"\"perDay\": {perDay.ToString(CultureInfo.InvariantCulture)}"));
    }

    /// <summary>
    /// The milestone scenario with each of <paramref name="changes"/> made, loaded from a copy of its file, with incidents
    /// held off so that only the Ring and the riders decide how the run goes (design §4.1).
    /// </summary>
    private static Scenario Copy(params (string From, string To)[] changes)
    {
        string json = File.ReadAllText(RoadToRivendellTests.ScenarioPath);
        foreach (var (from, to) in changes.Concat(
        [
            ("\"../calendars/shire-reckoning.json\"", $"\"{TestScenario.ShireCalendar}\""),
            ("\"../maps/road-to-rivendell.json\"", "\"map.json\""),
            ("\"../incidents/road-to-rivendell.json\"", "\"incidents.json\""),
        ]))
        {
            Assert.Contains(from, json, StringComparison.Ordinal);
            json = json.Replace(from, to, StringComparison.Ordinal);
        }

        return TestScenario.LoadWithFiles(
            json,
            File.ReadAllText(RepoPaths.Fixture("road-to-rivendell", "maps", "road-to-rivendell.json")),
            ("incidents.json", File.ReadAllText(RepoPaths.Fixture("road-to-rivendell", "incidents", "road-to-rivendell.json")))) with
        {
            Incidents = IncidentRules.None,
        };
    }
}
