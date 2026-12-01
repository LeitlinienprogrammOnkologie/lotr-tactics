using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// Named leaders matter in battle (spec "Battles"; design §9): each side's effective strength is raised by the best
/// leadership among its army leaders and the active characters of its side at the place, times the
/// <c>battles.leadershipBonus</c>.
/// </summary>
public class BattleLeadershipTests
{
    private static readonly string[] EvenArmies = [Army("guard", "west", "ashford"), Army("raiders", "east", "ashford")];

    [Fact]
    public void ASideStrikesHarderByItsBestLeadershipTimesTheLeadershipBonus()
    {
        // Without noise, at a casualty rate of 0.5: the king's leadership of 8 at a bonus of 0.05 makes the guard strike
        // 1.4 times as hard, so the raiders lose 1000 * 0.5 * 1.4 = 700, and the guard 1000 * 0.5 = 500.
        var run = Run.Start(
            Load(JsonWithPeople(
                [Led(Army("guard", "west", "ashford", morale: 100), "king"), Army("raiders", "east", "ashford", morale: 100)],
                [new Person("king", "west", "ashford", Leadership: 8)],
                battles: """{ "casualtyRate": 0.5, "noise": 0, "leadershipBonus": 0.05 }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal([("guard", 500), ("raiders", 300)], run.Armies.Select(a => (a.Id, a.Strength)));
    }

    [Theory]
    [InlineData("leader")]
    [InlineData("companion")]
    [InlineData("character beside the army")]
    public void ASideWithHighLeadershipPresentDoesBetterThanTheSameArmiesWithoutIt(string who)
    {
        // The king has leadership 10, so the guard strike half as hard again at the default bonus of 0.05.
        Person[] people = who switch
        {
            "leader" => [new("king", "west", "ashford", Leadership: 10)],
            "companion" => [new("captain", "west", "ashford", Leadership: 3, Company: "court"), new("king", "west", "ashford", Leadership: 10, Company: "court")],
            _ => [new("captain", "west", "ashford", Leadership: 3), new("king", "west", "ashford", Leadership: 10)],
        };
        string led = who == "leader" ? "king" : "captain";
        var with = Load(JsonWithPeople([Led(EvenArmies[0], led), EvenArmies[1]], people));
        var without = Load(JsonWithPeople(EvenArmies, [new("king", "west", "dunmere", Leadership: 10)]));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var strong = Run.Start(with, seed);
            var plain = Run.Start(without, seed);
            strong.SimulateTicks(2);
            plain.SimulateTicks(2);

            Assert.True(
                Raiders(strong) < Raiders(plain),
                $"Seed {seed}: the raiders kept {Raiders(strong)} against the led guard and {Raiders(plain)} against the guard alone.");
            Assert.True(Guard(strong) >= Guard(plain), $"Seed {seed}: the led guard kept {Guard(strong)} and the guard alone {Guard(plain)}.");
        }
    }

    [Fact]
    public void LeadershipOfANeutralCharacterOrWithALeadershipBonusOf0AddsNothing()
    {
        var baseline = Run.Start(Load(JsonWithPeople(EvenArmies, [new("king", "west", "dunmere", Leadership: 10)])), seed: 3);
        var noBonus = Run.Start(
            Load(JsonWithPeople([Led(EvenArmies[0], "king"), EvenArmies[1]], [new("king", "west", "ashford", Leadership: 10)], battles: """{ "leadershipBonus": 0 }""")),
            seed: 3);
        var neutral = Run.Start(Load(JsonWithPeople(EvenArmies, [new("herder", "hillfolk", "ashford", Leadership: 10)])), seed: 3);

        foreach (var run in (Run[])[baseline, noBonus, neutral])
        {
            run.SimulateTick();
        }

        Assert.Equal(Raiders(baseline), Raiders(noBonus));
        Assert.Equal(Raiders(baseline), Raiders(neutral));
        Assert.Equal(Guard(baseline), Guard(noBonus));
        Assert.Equal(Guard(baseline), Guard(neutral));
    }

    private static int Raiders(Run run) => run.Armies.FirstOrDefault(a => a.Id == "raiders")?.Strength ?? 0;

    private static int Guard(Run run) => run.Armies.First(a => a.Id == "guard").Strength;
}
