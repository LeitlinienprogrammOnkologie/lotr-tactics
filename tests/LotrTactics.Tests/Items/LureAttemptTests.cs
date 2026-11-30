using LotrTactics.Core.Contests;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// A companion of an item's holder who feels its lure weighs taking the item against their other goals (design §5, §7):
/// taking it serves the goal to acquire it as far as they can expect to win the taking, and their own goals are served
/// only by keeping faith. If the lure wins, they try to take the item from the holder in a contest of prowess, and the
/// chronicle records the attempt, known to those travelling with them. The scenarios are <see cref="EncounterScenario"/>s
/// with the walker holding the trinket, the friend travelling with the walker, and the rider waiting at Coldwell.
/// </summary>
public class LureAttemptTests
{
    [Fact]
    public void ACompanionWithALowWillTriesToTakeTheItemFromItsHolderAndUsuallyWinsAnUnevenContest()
    {
        // A lure of 10 pulls on the friend's will of 10 with a weight of 9. The friend's prowess of 10 against the walker's
        // 1 wins the taking nearly always (0.989).
        var scenario = Load(strength: 10, friendsWill: 10, friend: new Stats(Prowess: 10), walker: new Stats(Prowess: 1));
        int took = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            var attempt = Assert.Single(run.LureAttempts);
            Assert.Equal((0, "trinket", "friend", "walker"), (attempt.Tick, attempt.Item, attempt.Character, attempt.Holder));
            var entries = run.Chronicle.Entries.Skip(1).Select(EncounterTests.Known).ToList();
            Assert.Equal("23 September 3018: The friend tries to take the trinket from The walker. [travellers]", entries[0]);
            if (!attempt.Took)
            {
                Assert.Equal("walker", run.HolderOf("trinket"));
                Assert.Single(entries);
                continue;
            }

            took++;
            Assert.Equal("friend", run.HolderOf("trinket"));
            Assert.Equal([new ItemTransfer(0, "trinket", From: "walker", To: "friend")], run.ItemTransfers);
            Assert.Equal(["23 September 3018: The friend takes the trinket from The walker. [travellers]"], entries.Skip(1));
        }

        Assert.InRange(took, 18, 20);
    }

    [Fact]
    public void AnAttemptThatFailsLeavesTheItemWithItsHolder()
    {
        // The friend's prowess of 1 against the walker's 10 nearly always loses (0.989), but with no goals of their own,
        // the friend still tries.
        var scenario = Load(strength: 10, friendsWill: 10, friend: new Stats(Prowess: 1), walker: new Stats(Prowess: 10));
        int failed = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            if (!Assert.Single(run.LureAttempts).Took)
            {
                failed++;
                Assert.Equal("walker", run.HolderOf("trinket"));
                Assert.Empty(run.ItemTransfers);
                Assert.Equal(
                    ["23 September 3018: The friend tries to take the trinket from The walker. [travellers]"],
                    run.Chronicle.Entries.Skip(1).Select(EncounterTests.Known));
            }
        }

        Assert.InRange(failed, 18, 20);
    }

    [Theory]
    [InlineData(0.5, true)]
    [InlineData(1.5, false)]
    public void ACompanionKeepsFaithWhileTheirOwnGoalsOutweighThePull(double friendsGoal, bool tries)
    {
        // A lure of 4 pulls on the friend's will of 50 with a weight of 2. Even prowess gives the taking one chance in two,
        // so taking the trinket is worth 1 to the friend, against the weight of their own goal.
        var scenario = Load(strength: 4, friendsWill: 50, friendsGoal: friendsGoal);
        Assert.Equal(0.5, ContestCurve.Default.Chance(5, 5));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();

        Assert.Equal(tries, run.LureAttempts.Count == 1);
    }

    [Theory]
    [InlineData(10, 1, true)]     // wins the taking 0.989 of the time: worth 1.98 against 1.5
    [InlineData(5, 5, false)]     // one time in two: worth 1
    public void ACompanionWeighsTheChanceOfWinningTheTaking(int friendsProwess, int walkersProwess, bool tries)
    {
        var scenario = Load(
            strength: 4, friendsWill: 50, friendsGoal: 1.5, friend: new Stats(Prowess: friendsProwess), walker: new Stats(Prowess: walkersProwess));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();

        Assert.Equal(tries, run.LureAttempts.Count == 1);
    }

    [Fact]
    public void OnlyCompanionsTryToTakeTheItem()
    {
        // The rider, on the good side and alone at Ashford with the walkers, feels the lure but travels with no one who
        // holds the trinket.
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            LureScenario.WithItems(
                EncounterScenario.Json(huntersDisposition: 100), WillScenario.Item("trinket", holder: "walker", LureScenario.Lure(strength: 10))),
            "rider",
            "\"will\": 10"));

        var run = Run.Start(scenario, seed: 1);
        Assert.NotEmpty(run.LureGoalsOf("rider"));
        run.SimulateTick();

        Assert.Empty(run.LureAttempts);
        Assert.Equal("walker", run.HolderOf("trinket"));
    }

    /// <param name="friendsGoal">The weight of the friend's goal to be at Ashford, where the walkers stay, or null for none.</param>
    private static Scenario Load(double strength, double friendsWill, double? friendsGoal = null, Stats? friend = null, Stats? walker = null)
    {
        string json = LureScenario.WithItems(
            EncounterScenario.Json(friend: friend ?? new Stats(), walker: walker, ridersAt: "coldwell"),
            WillScenario.Item("trinket", holder: "walker", LureScenario.Lure(strength)));
        if (friendsGoal is { } weight)
        {
            json = LureScenario.WithGoal(json, "friend", FormattableString.Invariant($$"""{ "kind": "reachPlace", "place": "ashford", "weight": {{weight}} }"""));
        }

        return EncounterScenario.Load(WillScenario.WithPools(json, "friend", FormattableString.Invariant($"\"will\": {friendsWill}")));
    }
}
