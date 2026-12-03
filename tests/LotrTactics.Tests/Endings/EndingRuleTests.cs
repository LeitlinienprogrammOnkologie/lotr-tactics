using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using static LotrTactics.Tests.Encounters.EncounterTests;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Endings;

/// <summary>
/// The ending rule (design §10), checked at the end of every tick: once a side has no active characters, its last stand
/// opens. If it closes with the side still empty, the other side wins. Only named characters on a side count. The
/// scenarios are <see cref="EndingScenario"/>s, with two sides, whose deadline lies far beyond any last stand. The rule
/// over more sides is in <see cref="ManySidesEndingRuleTests"/>.
/// </summary>
public class EndingRuleTests
{
    /// <summary>
    /// The rider spots the walkers by their poor stealth (0.989 a day) and takes the hopelessly outfought walker nearly
    /// always (0.989). The walker, as stealthy as a stone, seldom gets away (0.011 a day), and when they do, the rider,
    /// still standing over them, takes them again the next day. The bystander, neutral, travels with the walker and fights
    /// as well as the rider, so gets away from the first encounter one time in two, and is left alone after it.
    /// </summary>
    private static string WalkerTakenAtAshford(int travellersDisposition = 100, int huntersDisposition = -100, string lengths = "") =>
        EndingScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10),
            bystander: new Stats(Prowess: 10, Stealth: 1, Perception: 1),
            travellersDisposition: travellersDisposition,
            huntersDisposition: huntersDisposition,
            lengths: lengths);

    [Theory]
    [InlineData(100, -100, "evil-wins", "the evil side wins.")]
    [InlineData(-100, 100, "good-wins", "the good side wins.")]
    public void WhenASidesLastStandClosesWithNoActiveCharacterTheOtherSideWins(int travellers, int hunters, string ending, string closing)
    {
        var scenario = EndingScenario.Load(WalkerTakenAtAshford(travellers, hunters));
        int heldThroughout = 0, bystanderStanding = 0;

        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = Run.Complete(scenario, seed);
            if (run.StateChanges.Any(c => c.Character == "rider"))
            {
                continue; // the walkers spotted the rider too, and the bystander overcame them (0.006)
            }

            var lastFall = run.StateChanges.Last(c => c.Character == "walker");
            Assert.NotEqual(CharacterState.Active, lastFall.To);
            Assert.Equal((ending, lastFall.Tick + 90), (run.EndedBy, run.Tick));
            Assert.Equal($"{run.Chronicle.Entries[^1].Date}: {closing} [travellers, hunters]", Known(run.Chronicle.Entries[^1]));
            if (run.StateChanges.Count(c => c.Character == "walker") == 1)
            {
                heldThroughout++;
                Assert.Equal("23 December 3018", run.Chronicle.Entries[^1].Date);
            }

            bystanderStanding += run.StateOf("bystander") == CharacterState.Active ? 1 : 0;
        }

        Assert.True(heldThroughout >= 8, $"The walker was held throughout in only {heldThroughout} of 40 runs.");
        Assert.True(bystanderStanding >= 10, $"The neutral bystander was still active at the end of only {bystanderStanding} of 40 runs.");
    }

    [Fact]
    public void ASubduedCharacterWhoEscapesDuringTheLastStandRevivesTheirSide()
    {
        // As before, but the walker is as stealthy as can be: they get away from the rider at 0.924 a day, and the rider
        // seldom spots them again (0.076 a day). The last stand lasts 3 days.
        var scenario = EndingScenario.Load(EndingScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 10, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 5),
            bystander: new Stats(Prowess: 10, Stealth: 1, Perception: 1),
            lengths: "\"lastStandDays\": 3,"));
        int checkedRuns = 0;

        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.StateOf("walker") != CharacterState.Subdued || run.StateOf("rider") != CharacterState.Active)
            {
                continue; // the walker got away, or the walkers spotted the rider too and the bystander overcame them
            }

            Assert.Equal((0, null), (run.LastStandOf("good"), run.LastStandOf("evil")));
            run.SimulateTick();
            if (run.StateOf("walker") != CharacterState.Active)
            {
                continue;
            }

            checkedRuns++;
            Assert.Null(run.LastStandOf("good"));
            run.SimulateTick();
            run.SimulateTick();
            Assert.False(run.IsOver);
        }

        Assert.True(checkedRuns >= 10, $"Only {checkedRuns} of 40 runs had the walker taken and getting away the next day.");
    }

    [Theory]
    [InlineData("", 90, "23 December 3018")]
    [InlineData("\"lastStandDays\": 0,", 0, "23 September 3018")]
    public void WhenBothSidesLoseTheirLastActiveCharacterOnTheSameTickAndNeitherRevivesTheRunIsADraw(string lengths, int tick, string date)
    {
        // The walker and the rider, alone and evenly matched, nearly always spot each other, so both are at risk: each
        // is killed one time in four.
        var scenario = EndingScenario.Load(EndingScenario.Json(
            walker: new Stats(Stealth: 1, Perception: 10), rider: new Stats(Stealth: 1, Perception: 10), lengths: lengths));
        int checkedRuns = 0;

        for (ulong seed = 1; seed <= 200; seed++)
        {
            var run = Run.Complete(scenario, seed);
            if (run.StateChanges is not [{ To: CharacterState.Killed, Tick: 0 }, { To: CharacterState.Killed, Tick: 0 }])
            {
                continue;
            }

            checkedRuns++;
            Assert.Equal((EndingRule.Draw, tick), (run.EndedBy, run.Tick));
            Assert.Equal(
                $"{date}: neither side has anyone left, and the run is a draw. [travellers, hunters]",
                Known(run.Chronicle.Entries[^1]));
        }

        Assert.True(checkedRuns >= 5, $"Only {checkedRuns} of 200 runs had both the walker and the rider killed.");
    }
}
