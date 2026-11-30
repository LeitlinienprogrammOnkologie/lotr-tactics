using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using static LotrTactics.Tests.Encounters.EncounterTests;

namespace LotrTactics.Tests.Endings;

/// <summary>
/// The stall rule (design §10): a run in which no character changes state for as long as the scenario's stall rule waits,
/// 365 days unless it says otherwise, ends as undecided. The scenarios are <see cref="EndingScenario"/>s.
/// </summary>
public class StallRuleTests
{
    [Fact]
    public void ARunInWhichNoCharacterChangesStateFor365DaysEndsAsUndecided()
    {
        // The walkers wait at Ashford and the riders at Coldwell, so they never meet.
        var scenario = EndingScenario.Load(EndingScenario.Json(ridersAt: "coldwell"));

        var run = Run.Complete(scenario, seed: 1);

        Assert.Empty(run.StateChanges);
        Assert.Equal((EndingRule.Undecided, 365), (run.EndedBy, run.Tick));
        Assert.Equal(
            "23 September 3019: nothing has changed for too long, and the run ends undecided. [travellers, hunters]",
            Known(run.Chronicle.Entries[^1]));
    }

    [Fact]
    public void TheStallRuleWaitsFromTheLastChangeOfState()
    {
        // The walker sets out from Dunmere for Coldwell, two days away, and is nearly always taken on arriving there, where
        // the rider waits. Seldom getting away, the walker is taken again if the rider spots them first. The stall rule
        // waits 10 days, well within the last stand of 30.
        var scenario = EndingScenario.Load(EndingScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1),
            walkerGoes: "coldwell",
            walkersAt: "dunmere",
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10),
            ridersAt: "coldwell",
            lengths: "\"lastStandDays\": 30, \"stallDays\": 10,"));
        int changedAfterTheStart = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(scenario, seed);

            int lastChange = run.StateChanges.Count == 0 ? 0 : run.StateChanges[^1].Tick;
            Assert.Equal((EndingRule.Undecided, lastChange + 10), (run.EndedBy, run.Tick));
            changedAfterTheStart += lastChange > 0 ? 1 : 0;
        }

        Assert.True(changedAfterTheStart >= 15, $"Only {changedAfterTheStart} of 20 runs had a change of state after the first day.");
    }
}
