using LotrTactics.Core.Characters;
using LotrTactics.Core.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// Characters can't shelter beside a hostile army for free (spec "Battles"; design §9). A company with no army of its side
/// at a place where a hostile army stands is overrun: unless it first slips away, its weakest stealth against the army's
/// perception (5, as an army has no ratings), each of its active characters makes the battle risk contest against twice
/// the battle danger.
/// </summary>
public class OverrunTests
{
    [Theory]
    [InlineData(10, 0, 4)]
    [InlineData(1, 14, 20)]
    public void ACompanyBesideAHostileArmyIsOverrunUnlessItSlipsAway(int stealth, int fewest, int most)
    {
        // At a danger of 10 an overrun character of prowess 5 faces 20 and always falls. A stealth of 10 slips away from
        // the horde 0.92 of the time, a stealth of 1 only 0.12.
        var scenario = Load(JsonWithPeople(
            [Army("horde", "east", "brookend", strength: 5000)],
            [new Person("wanderer", "west", "brookend", Stealth: stealth)],
            battles: """{ "battleDanger": 10 }"""));

        int fallen = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            fallen += run.StateOf("wanderer") == CharacterState.Active ? 0 : 1;
        }

        Assert.InRange(fallen, fewest, most);
    }

    [Fact]
    public void ACharacterWhoFallsInAnOverrunIsKnownToFallToTheirFactionAndTheArmys()
    {
        var scenario = Load(JsonWithPeople(
            [Army("horde", "east", "brookend", strength: 5000)],
            [new Person("wanderer", "west", "brookend", Stealth: 1)],
            battles: """{ "battleDanger": 10 }"""));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.StateOf("wanderer") == CharacterState.Active)
            {
                continue;
            }

            var entry = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("The wanderer", StringComparison.Ordinal) && e.Text.Contains("The horde at Brookend", StringComparison.Ordinal));
            Assert.Equal(["west", "east"], entry.KnownTo);
            return;
        }

        Assert.Fail("The wanderer never fell.");
    }

    [Fact]
    public void ANeutralCompanyIsNeverOverrunButKnowsOfABattleBesideIt()
    {
        // The herder, of the neutral hillfolk, stands at Ashford where the guard and the raiders fight; at a danger of 10
        // anyone at risk would fall.
        var scenario = Load(JsonWithPeople(
            [Army("guard", "west", "ashford"), Army("raiders", "east", "ashford"), Army("horde", "east", "brookend")],
            [new Person("herder", "hillfolk", "ashford", Stealth: 1), new Person("drover", "hillfolk", "brookend", Stealth: 1)],
            battles: """{ "battleDanger": 10 }"""));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            Assert.Empty(run.StateChanges);
            Assert.Equal(["west", "east", "hillfolk"], run.Chronicle.Entries.Single(e => e.Text.Contains("battle is joined", StringComparison.Ordinal)).KnownTo);
        }
    }
}
