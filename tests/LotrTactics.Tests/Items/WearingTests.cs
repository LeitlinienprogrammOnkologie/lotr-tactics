using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Knowledge;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// Wearing an item (design §5): its holder's utility AI (ADR-0002) puts it on when the chance of escaping it gives is
/// worth the signal it sends and the will it costs, for example in a losing encounter. The scenarios are
/// <see cref="EncounterScenario"/>s with the walker, of the travellers, holding the trinket, and the rider, of the
/// hunters, at Ashford with them unless the test says otherwise.
/// </summary>
public class WearingTests
{
    private const string Fallen = "23 September 3018: The riders fall upon The walkers at Ashford. [travellers, hunters]";

    [Fact]
    public void AHolderFallenUponInALosingEncounterPutsTheItemOnAndTheChronicleRecordsIt()
    {
        // The rider spots the walker nine times in ten (0.924), and the walker, far the weaker fighter, would get away
        // one time in a hundred (0.011) without the trinket's stealth bonus.
        var scenario = Load(
            walker: new Stats(Prowess: 1, Stealth: 3, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: EncounterScenario.Hunters));
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.Step();
            var entries = run.Chronicle.Entries.Select(EncounterTests.Known).ToList();
            if (!entries.Contains(Fallen))
            {
                Assert.Empty(run.Wearings);
                continue;
            }

            fallenUpon++;
            Assert.Equal([new ItemWorn(0, "trinket", "walker")], run.Wearings);
            Assert.Equal("23 September 3018: The walker puts on the trinket. [travellers, hunters]", entries[entries.IndexOf(Fallen) + 1]);
        }

        Assert.InRange(fallenUpon, 10, 20);
    }

    [Fact]
    public void WornTheItemLetsItsHolderSlipAwayFromAFightTheyWouldLose()
    {
        // Wearing the trinket, the walker's stealth of 3 and its bonus of 8 against the rider's perception of 8 slip away
        // eight times in ten (0.818), where they would fight free one time in a hundred.
        var scenario = Load(
            walker: new Stats(Prowess: 1, Stealth: 3, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: EncounterScenario.Hunters));
        int fallenUpon = 0, escaped = 0;

        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.Step();
            if (run.Wearings.Count == 0)
            {
                continue;
            }

            fallenUpon++;
            if (run.StateOf("walker") == CharacterState.Active)
            {
                escaped++;
                Assert.Equal("walker", run.HolderOf("trinket"));
                Assert.Equal(["walker"], run.Companies.Single(c => c.Id == "walkers").Members);
            }
        }

        Assert.InRange(fallenUpon, 20, 40);
        Assert.InRange(escaped, fallenUpon * 6 / 10, fallenUpon);
    }

    [Fact]
    public void EachUseSignalsTheNamedFactionWhichLearnsAtOnceWhereTheHolderIsAndThatTheyHoldTheItem()
    {
        // The watchers have no one anywhere near Coldwell, but the trinket's signal goes to them. The walker is so badly
        // outmatched that slipping away is worth telling them.
        var scenario = EncounterScenario.Load(WornScenario.WithItems(
            EncounterScenario.Json(
                walker: new Stats(Prowess: 1, Stealth: 3, Perception: 1),
                rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8),
                walkersAt: "coldwell",
                ridersAt: "coldwell"),
            WillScenario.Item("trinket", holder: "walker", WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: WornScenario.Watchers))));
        int signals = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            Assert.Null(run.BeliefsOf(WornScenario.Watchers).WhereIs("walker"));
            run.Step();
            if (run.Wearings.Count == 0)
            {
                continue;
            }

            signals++;
            var watchers = run.BeliefsOf(WornScenario.Watchers);
            var seen = new PositionBelief(new AtPlace("coldwell"), 0, scenario.Start);
            Assert.Equal((seen, seen), (watchers.WhereIs("walker"), watchers.WhereIsCompany("walkers")));
            Assert.Equal(new HolderBelief("walker", 0, scenario.Start), watchers.WhoHolds("trinket"));
            Assert.Contains("23 September 3018: The walker puts on the trinket. [travellers, watchers]", run.Chronicle.Entries.Select(EncounterTests.Known));
        }

        Assert.InRange(signals, 10, 20);
    }

    [Fact]
    public void OnADayTheHolderWearsTheItemTheirWillFallsByItsExtraDrainOnTopOfItsDrain()
    {
        var scenario = Load(
            walker: new Stats(Prowess: 1, Stealth: 3, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8),
            WillScenario.Drain(perDay: 1),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 4, signalTo: EncounterScenario.Hunters));
        int worn = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.Step();
            if (run.Wearings.Count == 0)
            {
                Assert.Equal(99, run.PoolsOf("walker").Will);
                continue;
            }

            // The extra drain falls on whoever wore the trinket, the drain on whoever holds it at the end of the day.
            worn++;
            bool kept = run.HolderOf("trinket") == "walker";
            Assert.Equal(kept ? 95 : 96, run.PoolsOf("walker").Will);
            Assert.Equal(kept ? 100 : 99, run.PoolsOf("rider").Will);
        }

        Assert.InRange(worn, 10, 20);
    }

    [Fact]
    public void OnAQuietRoadTheHolderNeverPutsTheItemOn()
    {
        // The walker walks to Brookend and stays there, while the rider waits at Coldwell: no one ever falls upon them.
        var scenario = EncounterScenario.Load(WornScenario.WithItems(
            EncounterScenario.Json(walkerGoes: "brookend", ridersAt: "coldwell"),
            WillScenario.Item("trinket", holder: "walker", WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: EncounterScenario.Hunters))));

        var run = Run.Complete(scenario, seed: 1);

        Assert.True(run.Tick > 30);
        Assert.Empty(run.Wearings);
        Assert.Equal(100, run.PoolsOf("walker").Will);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("puts on", StringComparison.Ordinal));
    }

    [Fact]
    public void AHolderWhoWouldFightFreeAnywayDoesNotSpendTheirWillOnWearingTheItem()
    {
        // The walker, far the better fighter, gets away ninety-nine times in a hundred (0.989) as they are, so the
        // trinket would add less than one chance in a hundred, which is not worth the will it costs (2 of 100).
        var scenario = Load(
            walker: new Stats(Prowess: 10, Stealth: 3, Perception: 1),
            rider: new Stats(Prowess: 1, Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: EncounterScenario.Hunters));
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.Step();
            if (run.Chronicle.Entries.Select(EncounterTests.Known).Contains(Fallen))
            {
                fallenUpon++;
                Assert.Empty(run.Wearings);
            }
        }

        Assert.InRange(fallenUpon, 10, 20);
    }

    [Theory]
    [InlineData(EncounterScenario.Hunters, true)]
    [InlineData(EncounterScenario.Travellers, true)]
    [InlineData(WornScenario.Watchers, false)]
    public void AHolderWeighsTheSignalOnlyWhenItWouldTellAnEnemyWhereTheyAreThatItDoesNotKnow(string signalTo, bool putsItOn)
    {
        // An even fight: the walker gets away one time in two as they are, and the trinket would add four chances in ten
        // (0.818 x 0.5). The hunters have just seen where the walker is, and the travellers are the walker's own, but
        // the watchers are an enemy who knows nothing, and that is worth more to the walker than four chances in ten.
        var scenario = Load(
            walker: new Stats(Stealth: 3),
            rider: new Stats(Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: signalTo));
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.Step();
            if (run.Chronicle.Entries.Select(EncounterTests.Known).Contains(Fallen))
            {
                fallenUpon++;
                Assert.Equal(putsItOn, run.Wearings.Count == 1);
            }
        }

        Assert.InRange(fallenUpon, 10, 20);
    }

    [Theory]
    [InlineData(50, null, true)]
    [InlineData(10, null, false)]
    [InlineData(50, 40.0, false)]
    public void AHolderWillNotPutTheItemOnIfWearingItWouldSpendTheWillTheyHaveLeftBeforeItClaimsThem(double will, double? claimAt, bool putsItOn)
    {
        // A losing fight, and a signal to the hunters, who have just seen the walker: wearing the trinket costs only will,
        // 10 of it, which is all a will of 10 has left, and all a will of 50 has left before a claim at 40.
        string[] effects = claimAt is { } at
            ? [WornScenario.Worn(stealthBonus: 8, extraDrain: 10, signalTo: EncounterScenario.Hunters), WillScenario.Claim(willAtMost: at)]
            : [WornScenario.Worn(stealthBonus: 8, extraDrain: 10, signalTo: EncounterScenario.Hunters)];
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            WornScenario.WithItems(
                EncounterScenario.Json(walker: new Stats(Prowess: 1, Stealth: 3, Perception: 1), rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8)),
                WillScenario.Item("trinket", holder: "walker", effects)),
            "walker",
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"\"will\": {will}")));
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.Step();
            if (run.Chronicle.Entries.Select(EncounterTests.Known).Contains(Fallen))
            {
                fallenUpon++;
                Assert.Equal(putsItOn, run.Wearings.Count == 1);
            }
        }

        Assert.InRange(fallenUpon, 10, 20);
    }

    private static Scenario Load(Stats walker, Stats rider, params string[] effects) =>
        EncounterScenario.Load(WornScenario.WithItems(
            EncounterScenario.Json(walker: walker, rider: rider), WillScenario.Item("trinket", holder: "walker", effects)));
}
