using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Scenarios;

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
        // one time in a hundred (0.011). The trinket signals to the rider's own faction, so it does not hide the walker
        // from the rider, but slipping away one time in thirteen (0.076) is still worth 2 of the walker's will.
        var scenario = Load(
            walker: new Stats(Prowess: 1, Stealth: 3, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: EncounterScenario.Hunters));
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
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
    public void WornTheItemLetsItsHolderSlipAwayFromAnEncounterTheyWouldLose()
    {
        // Wearing the trinket, the walker's stealth of 3 and its bonus of 8 against the rider's perception of 8 slip away
        // eight times in ten (0.818), where they would fight free one time in a hundred. The trinket signals to the
        // watchers, so the rider's eyes are ordinary ones that it hides the walker from.
        var scenario = Load(
            walker: new Stats(Prowess: 1, Stealth: 3, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: WornScenario.Watchers));
        int fallenUpon = 0, escaped = 0;

        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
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

    [Theory]
    [InlineData(EncounterScenario.Travellers, null, 80, 100)]
    [InlineData(EncounterScenario.Hunters, null, 30, 70)]
    [InlineData(EncounterScenario.Hunters, 6.0, 0, 15)]
    public void TheItemHidesItsWearerFromOrdinaryEyesButTheEyesOfTheFactionItSignalsToSeeThemBetter(
        string signalTo, double? signalledBonus, int fewestPercent, int mostPercent)
    {
        // The walker's stealth of 8 against the rider's perception of 8 is an even contest, and the walker would fight
        // free one time in a hundred (0.011). Wearing the trinket costs no will, so the walker puts it on whenever they
        // are fallen upon. To eyes it does not signal to, its bonus of 6 hides the walker: they slip away nineteen times
        // in twenty (0.953). The rider's own faction it signals to, so to the rider the bonus is no help: one time in
        // two (0.5), and with a bonus of 6 to the faction it signals to, one time in twenty (0.047).
        var scenario = Load(
            walker: new Stats(Prowess: 1, Stealth: 8, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 6, extraDrain: 0, signalTo: signalTo, signalledBonus: signalledBonus));
        int fallenUpon = 0, escaped = 0;

        for (ulong seed = 1; seed <= 60; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (!run.Chronicle.Entries.Select(EncounterTests.Known).Contains(Fallen))
            {
                continue;
            }

            fallenUpon++;
            Assert.Equal([new ItemWorn(0, "trinket", "walker")], run.Wearings);
            escaped += run.StateOf("walker") == CharacterState.Active ? 1 : 0;
        }

        Assert.InRange(fallenUpon, 20, 60);
        Assert.InRange(escaped * 100, fallenUpon * fewestPercent, fallenUpon * mostPercent);
    }

    [Theory]
    [InlineData(WornScenario.Watchers, true)]
    [InlineData(EncounterScenario.Hunters, false)]
    public void AHolderDoesNotPutTheItemOnToSlipAwayFromTheEyesOfTheFactionItSignalsTo(string signalTo, bool putsItOn)
    {
        // A losing contest (0.011). Signalling to the watchers, the trinket hides the walker from the rider: slipping away
        // eight times in ten (0.818) is worth telling the watchers and 2 of the walker's will. Signalling to the rider's
        // own faction, which sees a wearer 4 better, it would let the walker slip away one time in a hundred (0.011),
        // which is not worth the will.
        var scenario = Load(
            walker: new Stats(Prowess: 1, Stealth: 3, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: signalTo, signalledBonus: 4));
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.Chronicle.Entries.Select(EncounterTests.Known).Contains(Fallen))
            {
                fallenUpon++;
                Assert.Equal(putsItOn, run.Wearings.Count == 1);
            }
        }

        Assert.InRange(fallenUpon, 10, 20);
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
            run.SimulateTick();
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
            run.SimulateTick();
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
    public void AHolderWhoWouldEscapeAnywayDoesNotSpendTheirWillOnWearingTheItem()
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
            run.SimulateTick();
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
        // An even contest: the walker gets away one time in two as they are, and the trinket would add four chances in ten
        // (0.818 x 0.5), or, signalling to the rider's own faction, whose eyes it does not fool, four in a hundred
        // (0.076 x 0.5). Either is worth 2 of the walker's will. The hunters have just seen where the walker is, and the
        // travellers are the walker's own, but the watchers are an enemy who knows nothing, and that is worth more to
        // the walker than four chances in ten.
        var scenario = Load(
            walker: new Stats(Stealth: 3),
            rider: new Stats(Stealth: 10, Perception: 8),
            WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: signalTo));
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.Chronicle.Entries.Select(EncounterTests.Known).Contains(Fallen))
            {
                fallenUpon++;
                Assert.Equal(putsItOn, run.Wearings.Count == 1);
            }
        }

        Assert.InRange(fallenUpon, 10, 20);
    }

    [Fact]
    public void ASignalToAFactionOfASideNotHostileToTheHoldersCostsNothing()
    {
        // As above, but the watchers are on a third side, allied with the walker's and hostile to the rider's: telling them
        // where the walker is costs nothing, so the walker puts the trinket on.
        string json = WornScenario.WithItems(
            EncounterScenario.Json(walker: new Stats(Stealth: 3), rider: new Stats(Stealth: 10, Perception: 8)),
            WillScenario.Item("trinket", holder: "walker", WornScenario.Worn(stealthBonus: 8, extraDrain: 2, signalTo: WornScenario.Watchers)));
        json = TestSides.WithDispositionsTowardEach(json);
        json = TestScenario.Replace(json, """{ "id": "evil", "name": "evil" }""", """{ "id": "evil", "name": "evil" }, { "id": "ally", "name": "the allies" }""");
        json = TestScenario.Replace(json, """ ["good", "evil"] ],""", """ ["good", "evil"], ["ally", "evil"] ],""");
        json = TestScenario.Replace(
            json,
            """ "name": "The watchers", "dispositions": { "good": -100, "evil": 100 }""",
            """ "name": "The watchers", "dispositions": { "ally": 100 }""");
        var scenario = EncounterScenario.Load(json);
        int fallenUpon = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.Chronicle.Entries.Select(EncounterTests.Known).Contains(Fallen))
            {
                fallenUpon++;
                Assert.Single(run.Wearings);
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
        // A losing contest, and a signal to the walker's own faction: wearing the trinket costs only will, 10 of it, which
        // is all a will of 10 has left, and all a will of 50 has left before a claim at 40.
        string[] effects = claimAt is { } at
            ? [WornScenario.Worn(stealthBonus: 8, extraDrain: 10, signalTo: EncounterScenario.Travellers), WillScenario.Claim(willAtMost: at)]
            : [WornScenario.Worn(stealthBonus: 8, extraDrain: 10, signalTo: EncounterScenario.Travellers)];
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
            run.SimulateTick();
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
