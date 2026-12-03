using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.GeneratedWorlds;

/// <summary>The generated world (<see cref="GeneratedWorld"/>): its size, its length, and that a war goes on in it.</summary>
public class GeneratedWorldTests
{
    [Fact]
    public void SizeOneIsAboutThePlannedWorldAndALargerSizeIsThatManyTimesAsLarge()
    {
        var planned = GeneratedWorld.Load(seed: 1, size: 1, days: 182);
        var larger = GeneratedWorld.Load(seed: 1, size: 2, days: 182);

        Assert.Equal((150, 140, 40), (planned.Map.Places.Count, planned.Characters.Count, planned.Armies.Count));
        Assert.Equal((300, 280, 80), (larger.Map.Places.Count, larger.Characters.Count, larger.Armies.Count));
    }

    [Fact]
    public void ASeedAlwaysGivesTheSameWorldAndAnotherSeedGivesAnother()
    {
        var world = GeneratedWorld.Texts(seed: 1, size: 1, days: 30);

        Assert.Equal(world, GeneratedWorld.Texts(seed: 1, size: 1, days: 30));
        Assert.NotEqual(world["map.json"], GeneratedWorld.Texts(seed: 2, size: 1, days: 30)["map.json"]);
        Assert.NotEqual(world["scenario.json"], GeneratedWorld.Texts(seed: 2, size: 1, days: 30)["scenario.json"]);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(50)]
    public void ARunPlaysExactlyTheWorldsLength(int days)
    {
        var run = Run.Start(GeneratedWorld.Load(seed: 1, size: 1, days), seed: 1);

        for (int day = 1; day <= days; day++)
        {
            Assert.False(run.IsOver, $"The run ended before day {day}.");
            run.SimulateTick();
        }

        Assert.Equal("the-last-day", run.EndedBy);
    }

    [Fact]
    public void ALongerWorldIsTheSameOnePlayedOn()
    {
        var shorter = Run.Complete(GeneratedWorld.Load(seed: 1, size: 1, days: 20), seed: 1).Chronicle.Entries;
        var longer = Run.Complete(GeneratedWorld.Load(seed: 1, size: 1, days: 30), seed: 1).Chronicle.Entries;

        var beforeItsEnding = shorter.SkipLast(1).Select(e => e.Text).ToList();
        Assert.Equal(beforeItsEnding, longer.Take(beforeItsEnding.Count).Select(e => e.Text));
        Assert.True(longer.Count > shorter.Count);
    }

    [Fact]
    public void FactionsStandOnThreeSidesAndSomeOnNone()
    {
        var run = Run.Start(GeneratedWorld.Load(seed: 1, size: 1, days: 1), seed: 1);

        var sides = run.Scenario.Factions.GroupBy(f => run.Scenario.StartingSideOf(f.Id).Id).ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(new Dictionary<string, int> { ["north"] = 4, ["heart"] = 4, ["south"] = 4, ["neutral"] = 3 }, sides);
    }

    /// <summary>A world in which nothing happened would cost little, and say nothing about the planned one.</summary>
    [Fact]
    public void AWarGoesOnInItWithSomeOnTheMoveAndMostAtHome()
    {
        const int Days = 90;
        var run = Run.Start(GeneratedWorld.Load(seed: 1, size: 1, Days), seed: 1);
        int companyDays = 0;
        int moves = 0;
        while (!run.IsOver)
        {
            var before = run.Companies.ToDictionary(c => c.Id, c => c.Position, StringComparer.Ordinal);
            run.SimulateTick();
            companyDays += run.Companies.Count;
            moves += run.Companies.Count(c => before.TryGetValue(c.Id, out var stood) && stood != c.Position);
        }

        Assert.InRange((double)moves / companyDays, 0.1, 0.25);
        Assert.Contains(run.AnchorRolls, roll => roll.Fired);
        var kinds = run.Chronicle.Entries.Select(e => e.Kind).ToHashSet(StringComparer.Ordinal);
        Assert.Superset(
            new HashSet<string>(["armyArrival", "battleBegins", "placeCaptured", "armySightingAtPlace", "sightingOnRoute", "killedInBattle"], StringComparer.Ordinal),
            kinds);
    }
}
