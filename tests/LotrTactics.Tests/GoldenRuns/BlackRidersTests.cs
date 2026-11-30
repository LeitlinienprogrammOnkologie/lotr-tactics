using LotrTactics.Core.Decisions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The Nazgûl in the milestone-1 scenario: the Nine of the Mordor faction, riding in two companies. Those who hunt the
/// Ring follow whoever Mordor believes holds it: at first Frodo, the Ring-bearer. Everything about them is scenario
/// data (ADR-0005).
/// </summary>
public class BlackRidersTests
{
    private static readonly Scenario Scenario = Milestone.Scenario;

    [Fact]
    public void TheNineRideInTwoCompaniesForMordorWhichBelievesFrodoHoldsTheRing()
    {
        var mordor = Assert.Single(Scenario.Factions, f => f.Id == Milestone.Mordor);
        Assert.Equal([new ItemHolding("one-ring", "frodo")], mordor.BelievedHolders);

        var riders = Scenario.Companies.Where(c => c.Members.Intersect(mordor.Members).Any()).ToList();
        Assert.Equal(["black-riders", "witch-kings-riders"], riders.Select(c => c.Id));
        Assert.Equal(mordor.Members.Order(), riders.SelectMany(c => c.Members).Order());
        Assert.All(
            riders.SelectMany(c => c.Members).SelectMany(r => Scenario.Character(r).Goals).OfType<HuntItemGoal>(),
            hunt => Assert.Equal("one-ring", hunt.Item));
    }

    [Fact]
    public void MordorsViewOfTheChronicleFollowsTheRiders()
    {
        var riders = Scenario.Companies.Where(c => c.Members.All(m => Scenario.FactionOf(m) == Milestone.Mordor)).ToList();

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(Scenario, seed);

            Assert.Contains(run.Chronicle.ViewOf(Milestone.Mordor), e => riders.Exists(r => e.Text.Contains(r.Name, StringComparison.Ordinal)));
        }
    }
}
