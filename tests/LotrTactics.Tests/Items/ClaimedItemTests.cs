using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>
/// A holder who has claimed an item will not give it up (design §5): they refuse to hand it over. It can still be taken
/// from them by force, as captors take what those they overcame carried, and then their claim lapses. Every change of
/// hands goes through <see cref="ItemHolders"/>, so the refusal is tested there; nothing in a run hands an item over
/// willingly yet. The scenarios are <see cref="EncounterScenario"/>s.
/// </summary>
public class ClaimedItemTests
{
    [Fact]
    public void AHolderHandsOverAnItemTheyHaveNotClaimedButRefusesOnceTheyHave()
    {
        var items = new ItemHolders(EncounterScenario.Load(WillScenario.WithItems(
            EncounterScenario.Json(friend: new Stats()),
            WillScenario.Item("trinket", holder: "walker", WillScenario.Claim()),
            WillScenario.Item("token", holder: "walker", WillScenario.Claim()))));

        Assert.NotNull(items.Claim("trinket", tick: 3));

        Assert.Null(items.HandOver("trinket", to: "friend", tick: 4));
        Assert.Equal(new ItemTransfer(4, "token", From: "walker", To: "friend"), items.HandOver("token", to: "friend", tick: 4));
        Assert.Equal(("walker", "friend"), (items.HolderOf("trinket"), items.HolderOf("token")));
        Assert.Equal([new ItemTransfer(4, "token", From: "walker", To: "friend")], items.Transfers);
    }

    [Fact]
    public void AClaimedItemCanBeTakenByForceAndTheClaimLapses()
    {
        var items = new ItemHolders(EncounterScenario.Load(WillScenario.WithItems(
            EncounterScenario.Json(friend: new Stats()), WillScenario.Item("trinket", holder: "walker", WillScenario.Claim()))));
        items.Claim("trinket", tick: 3);

        Assert.Equal(new ItemTransfer(4, "trinket", From: "walker", To: "rider"), items.Take("trinket", by: "rider", tick: 4));

        Assert.False(items.IsClaimed("trinket"));
        Assert.Equal(new ItemTransfer(5, "trinket", From: "rider", To: "friend"), items.HandOver("trinket", to: "friend", tick: 5));
        Assert.Equal([new ItemClaim(3, "trinket", "walker")], items.Claims);
    }

    [Fact]
    public void CaptorsTakeAClaimedItemFromTheClaimerTheyOvercame()
    {
        // Both factions start on the good side. The rider's will runs out on the first day, so the rider claims the
        // trinket and turns evil. From the second day the walker, who hunts the rider and spots and outfights them nearly
        // always, falls upon the rider and takes the trinket.
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(
                EncounterScenario.Json(
                    walker: new Stats(Prowess: 10, Stealth: 10, Perception: 10),
                    rider: new Stats(Prowess: 1, Stealth: 1, Perception: 1),
                    walkerHunts: EncounterScenario.TheRider,
                    huntersDisposition: 100),
                WillScenario.Item("trinket", holder: "rider", WillScenario.Drain(perDay: 4), WillScenario.Claim())),
            "rider",
            "\"will\": 4"));
        int taken = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            Assert.Equal((CharacterState.Corrupted, TestSides.Evil), (run.StateOf("rider"), run.SideOf("rider")));
            run.SimulateTick();
            run.SimulateTick();

            if (run.StateOf("rider") is CharacterState.Subdued or CharacterState.Killed)
            {
                taken++;
                Assert.Equal(TestSides.Evil, run.SideOf("rider"));
                Assert.Equal("walker", run.HolderOf("trinket"));
                Assert.Equal("rider", Assert.Single(run.ItemTransfers).From);
            }
        }

        Assert.InRange(taken, 15, 20);
    }
}
