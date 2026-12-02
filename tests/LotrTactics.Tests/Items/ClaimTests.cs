using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>
/// The claim effect (design §5): a holder whose will falls to the item's claim threshold claims the item, and with it
/// their will fails: they become corrupted and switch side. The chronicle notes both. The scenarios are
/// <see cref="EncounterScenario"/>s with the walker, of the good side, holding the trinket, and the rider, of the evil
/// side, waiting at Coldwell unless the test says otherwise.
/// </summary>
public class ClaimTests
{
    [Fact]
    public void AHolderWhoseWillRunsOutBecomesCorruptedSwitchesSideAndClaimsTheItem()
    {
        // A will of 10 drained by 4 a day runs out on the third day, 25 September.
        var scenario = Load(walkersWill: 10, WillScenario.Drain(perDay: 4), WillScenario.Claim());

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();
        run.SimulateTick();
        Assert.Equal((CharacterState.Active, TestSides.Good), (run.StateOf("walker"), run.SideOf("walker")));
        Assert.Empty(run.Claims);
        run.SimulateTick();

        Assert.Equal((CharacterState.Corrupted, TestSides.Evil), (run.StateOf("walker"), run.SideOf("walker")));
        Assert.Equal([new StateChange(2, "walker", CharacterState.Active, CharacterState.Corrupted)], run.StateChanges);
        Assert.Equal([new ItemClaim(2, "trinket", "walker")], run.Claims);
        Assert.Equal("walker", run.HolderOf("trinket"));
        Assert.Equal(
            [
                "25 September 3018: the will of The walker fails. [travellers]",
                "25 September 3018: The walker claims the trinket and will not give it up. [travellers]",
            ],
            run.Chronicle.Entries.Skip(1).Select(EncounterTests.Known));
    }

    [Fact]
    public void AnItemCanClaimItsHolderBeforeTheirWillIsSpent()
    {
        // The claim threshold is 30: a will of 40 drained by 4 a day falls to 28 on the third day.
        var scenario = Load(walkersWill: 40, WillScenario.Drain(perDay: 4), WillScenario.Claim(willAtMost: 30));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal(28, run.PoolsOf("walker").Will);
        Assert.Equal([new ItemClaim(2, "trinket", "walker")], run.Claims);
        Assert.Equal([new StateChange(2, "walker", CharacterState.Active, CharacterState.Corrupted)], run.StateChanges);
    }

    [Fact]
    public void AWillThatRunsOutFailsEvenWithoutAClaimAndTheItemStaysUnclaimed()
    {
        var scenario = Load(walkersWill: 10, WillScenario.Drain(perDay: 4));

        var run = Run.Complete(scenario, seed: 1);

        Assert.Empty(run.Claims);
        Assert.Equal([new StateChange(2, "walker", CharacterState.Active, CharacterState.Corrupted)], run.StateChanges);
        Assert.Equal(
            "25 September 3018: the will of The walker fails. [travellers]",
            EncounterTests.Known(Assert.Single(run.Chronicle.Entries, e => e.Tick == 2)));
    }

    [Fact]
    public void AHolderClaimsAnItemOnceAndTheirWillFailsOnce()
    {
        var scenario = Load(walkersWill: 10, WillScenario.Drain(perDay: 4), WillScenario.Claim());

        var run = Run.Complete(scenario, seed: 1);

        Assert.True(run.Tick > 10);
        Assert.Equal([new ItemClaim(2, "trinket", "walker")], run.Claims);
        Assert.Single(run.StateChanges);
        Assert.Equal(2, run.Chronicle.Entries.Count(e => e.Tick == 2));
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Tick is > 2 and < 37);
    }

    private static Scenario Load(double walkersWill, params string[] effects) =>
        EncounterScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(EncounterScenario.Json(ridersAt: "coldwell"), WillScenario.Item("trinket", holder: "walker", effects)),
            "walker",
            $"\"will\": {walkersWill}"));
}
