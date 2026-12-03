using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.Runs;

/// <summary>What a run makes of the odds price and of what an anchor says of itself (design §3, §4, ADR-0010).</summary>
public class HingeTests
{
    private static readonly OddsPrice Odds = new(PerPoint: 2, Limit: 4, EarlyDays: 30, EarlyFactor: 1.5);

    /// <summary>
    /// Nothing in a run reads what an anchor follows (P10): the scenarios play the same runs when each anchor follows the
    /// next in the list, though most then follow one that hasn't rolled when they do.
    /// </summary>
    [Theory]
    [InlineData("road-to-rivendell", 10)]
    [InlineData("helms-deep", 10)]
    [InlineData("rohan-and-the-ents", 10)]
    [InlineData("the-ember-war", 1)]
    public void WhatAnAnchorFollowsChangesNothingInARun(string fixture, int seeds)
    {
        var scenario = Fixture(fixture);
        var following = scenario with
        {
            Anchors = [.. scenario.Anchors.Select((a, i) => a with { Follows = i + 1 < scenario.Anchors.Count ? scenario.Anchors[i + 1].Id : null })],
        };
        Assert.Contains(following.Anchors, a => a.Follows is not null);
        Placement placement = new(scenario.Anchors[0].Id, -30, Tick: 0);

        for (ulong seed = 1; seed <= (ulong)seeds; seed++)
        {
            AssertTheSame(Run.Complete(scenario, seed), Run.Complete(following, seed));
            AssertTheSame(Run.Complete(scenario, seed, [placement]), Run.Complete(following, seed, [placement]));
        }
    }

    [Fact]
    public void WhileFatePlacesNothingAScenarioPlaysTheSameWithEitherPrice()
    {
        var scenario = Fixture("road-to-rivendell");

        for (ulong seed = 1; seed <= 10; seed++)
        {
            AssertTheSame(
                Run.Complete(scenario, seed), Run.Complete(scenario with { Fate = new FateRules(Budget: 12, Odds) }, seed));
        }
    }

    [Fact]
    public void PlacingWithTheOddsPriceIsRefusedUntilTheRulesForItAreBuilt()
    {
        var scenario = Fixture("road-to-rivendell") with { Fate = new FateRules(Budget: 12, Odds) };
        Placement placement = new(scenario.Anchors[0].Id, +2, Tick: 0);

        var atTheStart = Assert.Throws<FateException>(() => Run.Complete(scenario, seed: 1, [placement]));
        var live = Assert.Throws<FateException>(() => Run.Start(scenario, seed: 1).Place(placement.Anchor, placement.Shift));

        Assert.Contains("odds", atTheStart.Message, StringComparison.Ordinal);
        Assert.Equal(atTheStart.Message, live.Message);
    }

    private static void AssertTheSame(Run expected, Run actual)
    {
        Assert.NotEmpty(expected.AnchorRolls);
        Assert.Equal(expected.Chronicle.ToText(), actual.Chronicle.ToText());
        Assert.Equal(expected.AnchorRolls, actual.AnchorRolls);
        Assert.Equal(expected.Fate.Placements, actual.Fate.Placements);
    }

    private static Scenario Fixture(string name) => ScenarioFile.Load(RepoPaths.Fixture(name, "scenarios", name + ".json"));
}
