using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The cast of the milestone-1 scenario (design §14): Frodo, Sam, Merry, Pippin, Strider, Glorfindel and the Nazgûl, and
/// how the run ends. Everything about them is scenario data drawn from the books (ADR-0005, design §13).
/// </summary>
public class MilestoneCastTests
{
    private static readonly Scenario Scenario = Milestone.Scenario;

    private static readonly string[] Hobbits = ["frodo", "sam", "merry", "pippin"];

    [Fact]
    public void TheFreePeoplesAreTheFourHobbitsStriderAndGlorfindelAndMordorIsTheNine()
    {
        var freePeoples = Assert.Single(Scenario.Factions, f => f.Id == Milestone.FreePeoples);
        var mordor = Assert.Single(Scenario.Factions, f => f.Id == Milestone.Mordor);

        Assert.Equal([.. Hobbits, "strider", "glorfindel"], freePeoples.Members);
        Assert.Equal(Milestone.Nine, mordor.Members);
        Assert.Equal(
            ["Frodo", "Sam", "Merry", "Pippin", "Strider", "Glorfindel", "The Witch-king"],
            [.. freePeoples.Members.Concat(["witch-king"]).Select(c => Scenario.Character(c).Name)]);
        Assert.All(freePeoples.Members, c => Assert.Equal(TestSides.Good, Scenario.SideOf(c)));
        Assert.All(mordor.Members, c => Assert.Equal(TestSides.Evil, Scenario.SideOf(c)));
    }

    [Fact]
    public void FourRidersComeToHobbitonAndTheWitchKingWatchesTheRoadFromWeathertopWithTheOtherFour()
    {
        var hobbits = Assert.Single(Scenario.Companies, c => c.Members.Contains("frodo"));
        var shire = Assert.Single(Scenario.Companies, c => c.Members.Contains("black-rider-1"));
        var road = Assert.Single(Scenario.Companies, c => c.Members.Contains("witch-king"));

        Assert.Equal(Hobbits, hobbits.Members);
        Assert.Equal(Milestone.Nine.Skip(1).Take(4), shire.Members);
        Assert.Equal(Milestone.Nine.Take(1).Concat(Milestone.Nine.Skip(5)), road.Members);
        Assert.Equal(["hobbiton", "hobbiton", "weathertop"], [Place(hobbits), Place(shire), Place(road)]);
        Assert.Equal("bree", Place(Assert.Single(Scenario.Companies, c => c.Members.Contains("strider"))));
        Assert.Equal("rivendell", Place(Assert.Single(Scenario.Companies, c => c.Members.Contains("glorfindel"))));
    }

    [Fact]
    public void EveryoneOfTheFreePeoplesHasAGoalSoNoCompanionIsWithoutSomethingToKeepFaithWith()
    {
        Assert.All(Hobbits, c => Assert.Equal([new ReachPlaceGoal("rivendell", 1)], Scenario.Character(c).Goals));
        Assert.Equal([new ReachPlaceGoal("bree", 1)], Scenario.Character("strider").Goals);
        Assert.Equal([new ReachPlaceGoal("rivendell", 1)], Scenario.Character("glorfindel").Goals);
    }

    [Fact]
    public void TheRidersInTheShireWaitAtBagEndForWordWhileTheWitchKingsRidersHuntTheRingFromTheStart()
    {
        Assert.All(Milestone.Nine.Skip(1).Take(4), r => Assert.Equal([new ReachPlaceGoal("hobbiton", 1)], Scenario.Character(r).Goals));
        Assert.All(
            Milestone.Nine.Take(1).Concat(Milestone.Nine.Skip(5)),
            r => Assert.Equal("one-ring", Assert.IsType<HuntItemGoal>(Assert.Single(Scenario.Character(r).Goals)).Item));
    }

    [Fact]
    public void NoHobbitIsAMatchForARiderButStriderIsNearlyOneAndGlorfindelIsMoreThanOne()
    {
        int Prowess(string c) => Scenario.Character(c).Ratings.Prowess;
        int bestHobbit = Hobbits.Max(Prowess);
        int weakestRider = Milestone.Nine.Min(Prowess);

        Assert.True(bestHobbit + 3 <= weakestRider, $"A hobbit's best prowess is {bestHobbit}, a rider's least {weakestRider}.");
        Assert.InRange(Prowess("strider"), weakestRider - 1, weakestRider);
        Assert.True(Prowess("glorfindel") > Milestone.Nine.Max(Prowess));
        Assert.Equal(Milestone.Nine.Max(Prowess), Prowess("witch-king"));
    }

    [Fact]
    public void HobbitsAreHardToSpotStriderHarderAndARiderSeesAboutAsWellAsAHobbitHides()
    {
        int Stealth(string c) => Scenario.Character(c).Ratings.Stealth;
        int Perception(string c) => Scenario.Character(c).Ratings.Perception;

        Assert.All(Hobbits, h => Assert.True(Stealth(h) > Milestone.Nine.Max(Stealth)));
        Assert.True(Stealth("strider") > Hobbits.Max(Stealth));
        Assert.All(Hobbits, h => Assert.True(Perception("strider") > Perception(h)));
        Assert.All(Milestone.Nine, r => Assert.InRange(Perception(r), Hobbits.Min(Stealth), Hobbits.Max(Stealth)));
    }

    [Fact]
    public void TheRunEndsWhenFrodoReachesRivendellWhenTheRingIsLostToTheEnemyOrOn30October()
    {
        Assert.Collection(
            Scenario.EndConditions,
            c =>
            {
                var reaches = Assert.IsType<ReachesEndCondition>(c);
                Assert.Equal(("frodo-reaches-rivendell", "frodo", "rivendell"), (reaches.Id, reaches.Character, reaches.Place));
            },
            c =>
            {
                var heldBy = Assert.IsType<HeldByEndCondition>(c);
                Assert.Equal(("ring-lost", "one-ring", TestSides.Evil), (heldBy.Id, heldBy.Item, heldBy.Side));
            },
            c =>
            {
                var date = Assert.IsType<DateEndCondition>(c);
                Assert.Equal(("out-of-time", "30 October 3018"), (date.Id, Scenario.Calendar.Format(date.Date)));
            });
    }

    private static string Place(Core.Characters.Company company) => Assert.IsType<Core.Maps.AtPlace>(company.Position).Place;
}
