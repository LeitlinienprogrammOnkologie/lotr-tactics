using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// When a holder is subdued or killed in an encounter (design §9), the winning side takes what they carried: each of
/// their items passes to a member of the company that overcame them, and the chronicle records it. The scenarios are
/// <see cref="EncounterScenario"/>s, everyone at Ashford, with the walker holding the trinket.
/// </summary>
public class CaptorsTakeItemsTests
{
    [Fact]
    public void ACaptorTakesTheItemsOfTheHolderTheyOverpowered()
    {
        // The rider spots the walker nearly always (0.989), and the walker is nearly always taken (0.978).
        var scenario = Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1), rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10)));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            Assert.Equal("walker", run.HolderOf("trinket"));

            run.SimulateTick();

            Assert.Equal("rider", run.HolderOf("trinket"));
            Assert.Equal([new ItemTransfer(0, "trinket", From: "walker", To: "rider")], run.ItemTransfers);
            Assert.Equal(
                [
                    "23 September 3018: The riders spot The walkers at Ashford. [hunters]",
                    "23 September 3018: The riders fall upon The walkers at Ashford. [travellers, hunters]",
                    "23 September 3018: The walker is taken by The riders. [travellers, hunters]",
                    "23 September 3018: The rider takes the trinket from The walker. [travellers, hunters]",
                ],
                run.Chronicle.Entries.Skip(1).Select(EncounterTests.Known));
        }
    }

    [Fact]
    public void TheKillerOfAHolderTakesWhatTheyCarriedAndAHolderWhoGetsAwayKeepsIt()
    {
        // In an even contest the walker gets away half the time, and is killed or taken a quarter of the time each.
        var scenario = Load(EncounterScenario.Json(walker: new Stats(Stealth: 1, Perception: 1), rider: new Stats(Stealth: 10, Perception: 10)));
        var outcomes = new HashSet<CharacterState>();

        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            var state = run.StateOf("walker");
            outcomes.Add(state);

            if (state == CharacterState.Active)
            {
                Assert.Equal("walker", run.HolderOf("trinket"));
                Assert.Empty(run.ItemTransfers);
                Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains(" takes ", StringComparison.Ordinal));
            }
            else
            {
                Assert.Equal("rider", run.HolderOf("trinket"));
                Assert.Equal([new ItemTransfer(0, "trinket", From: "walker", To: "rider")], run.ItemTransfers);
                Assert.Equal(
                    "23 September 3018: The rider takes the trinket from The walker. [travellers, hunters]",
                    EncounterTests.Known(run.Chronicle.Entries[^1]));
            }
        }

        Assert.Equal([CharacterState.Active, CharacterState.Subdued, CharacterState.Killed], outcomes.Order());
    }

    [Fact]
    public void TheItemsGoToTheFirstMemberOfTheWinningCompanyWhoIsStillActiveOrStayWithTheirHolderIfThereIsNone()
    {
        // Here the walkers are the evil side and the rider, who holds the trinket, the good side. The walker and the rider
        // hunt each other, everyone spots everyone, and the contests are even, so in the one encounter the rider may overcome the walker, the friend or both, and be
        // overcome by them. The walker comes first in the walkers.
        var scenario = EncounterScenario.Load(ItemScenario.WithItems(
            EncounterScenario.Json(
                walker: new Stats(Stealth: 1, Perception: 10),
                friend: new Stats(Stealth: 1, Perception: 10),
                rider: new Stats(Stealth: 1, Perception: 10),
                walkerHunts: EncounterScenario.TheRider,
                travellersDisposition: -100,
                huntersDisposition: 100),
            ItemScenario.Item("trinket", holder: "rider")));
        var takers = new HashSet<string>(StringComparer.Ordinal);

        for (ulong seed = 1; seed <= 300; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.StateOf("rider") == CharacterState.Active)
            {
                Assert.Equal("rider", run.HolderOf("trinket"));
                continue;
            }

            string? taker = new[] { "walker", "friend" }.FirstOrDefault(c => run.StateOf(c) == CharacterState.Active);
            Assert.Equal(taker ?? "rider", run.HolderOf("trinket"));
            Assert.Equal(taker is null ? [] : [new ItemTransfer(0, "trinket", "rider", taker)], run.ItemTransfers);
            Assert.Equal(run.ItemTransfers, Run.Complete(scenario, seed).ItemTransfers.Where(t => t.Tick == 0));
            takers.Add(taker ?? "no one");
        }

        Assert.Equal(["friend", "no one", "walker"], takers.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void WhenNoCaptorTakesAKilledHoldersItemsACompanionTakesThemUp()
    {
        // An anchor has the walker killed by the guard's company, which is on the walker's own side, so no one there takes
        // the trinket. The friend, who travelled with the walker, takes it up rather than leave it on the body.
        string json = Runs.EffectScenario.Json(ItemScenario.Item("trinket", holder: "walker"));
        var run = Run.Complete(
            Runs.EffectScenario.Load(json, Runs.EffectScenario.Anchor("fall", """{ "kind": "changeState", "character": "walker", "state": "killed", "byCompanyOf": "champion" }""")),
            seed: 1);

        Assert.Equal(CharacterState.Killed, run.StateOf("walker"));
        Assert.Equal("friend", run.HolderOf("trinket"));
        Assert.Equal([new ItemTransfer(0, "trinket", From: "walker", To: "friend")], run.ItemTransfers);
        Assert.Contains("23 September 3018: The friend takes the trinket from The walker.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void WhenTheKillersOfAHolderAreOvercomeInTheSameEncounterACompanionTakesUpWhatTheyCarried()
    {
        // The walker and the rider hunt each other and are evenly matched; the friend outmatches the rider. Where the rider
        // kills the walker but is overcome by the walkers too, no one among the riders is left to take the trinket, so
        // the friend takes it up.
        var scenario = Load(EncounterScenario.Json(
            walker: new Stats(Stealth: 1, Perception: 10),
            friend: new Stats(Prowess: 10, Stealth: 1, Perception: 10, Leadership: 5),
            rider: new Stats(Stealth: 1, Perception: 10),
            walkerHunts: EncounterScenario.TheRider));
        int takenUp = 0;

        for (ulong seed = 1; seed <= 300; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.StateOf("walker") != CharacterState.Killed || run.StateOf("rider") == CharacterState.Active)
            {
                continue;
            }

            takenUp++;
            Assert.Equal(run.StateOf("friend") == CharacterState.Active ? "friend" : "walker", run.HolderOf("trinket"));
        }

        Assert.True(takenUp >= 5, $"The rider killed the walker and was overcome in {takenUp} of 300 runs.");
    }

    private static Scenario Load(string json) => EncounterScenario.Load(ItemScenario.WithItems(json, ItemScenario.Item("trinket", holder: "walker")));
}
