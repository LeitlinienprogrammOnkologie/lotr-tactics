using LotrTactics.Core.Characters;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The first three months of the War of the Ring with its cast and armies (ticket 26), from 23 September to 23 December
/// 3018, played without the anchors, the Ring and its verdicts (ticket 27, WarOfTheRing.CastAndArmies), so no army is
/// roused: every one holds its home, as the review has them (armies, "Every army starts at its home, and its one goal is to
/// hold it").
/// </summary>
public class WarOfTheRingThreeMonthsTests
{
    private const int ThreeMonths = 90;

    private static readonly Scenario Scenario = WarOfTheRing.CastAndArmies;

    public static TheoryData<ulong> Seeds { get; } = [1, 2, 3, 4, 5];

    /// <summary>
    /// Every army stands at its home on every day, with the strength and morale it started with: none marches, fights or is
    /// broken, and no place changes owner. Armies see only those at their own place or on a way from it, and no enemy
    /// comes to any army's home, so none meets anyone: no entry of the chronicle names an army, and no one is slain or taken.
    /// </summary>
    [Theory]
    [MemberData(nameof(Seeds))]
    public void NoArmyLeavesItsHomeMeetsAnEnemyOrFights(ulong seed)
    {
        var run = Run.Start(Scenario, seed);
        var home = Scenario.Armies.Select(a => (a.Id, a.Position, a.Strength, a.Morale)).ToList();

        for (int day = 0; day < ThreeMonths; day++)
        {
            run.SimulateTick();
            Assert.Equal(home, run.Armies.Select(a => (a.Id, a.Position, a.Strength, a.Morale)));
        }

        Assert.Equal("23 December 3018", Scenario.Calendar.Format(run.Date));
        Assert.Empty(run.BrokenArmies);
        Assert.Empty(run.Captures);
        Assert.All(Scenario.Places, p => Assert.Equal((p.Place, p.Owner), (p.Place, run.OwnerOf(p.Place))));
        Assert.All(run.Chronicle.Entries, entry => Assert.DoesNotContain(Scenario.Armies, a => entry.Text.Contains(a.Name, StringComparison.Ordinal)));
        Assert.All(Scenario.Characters, c => Assert.Equal((c.Id, CharacterState.Active), (c.Id, run.StateOf(c.Id))));
    }
}
