using LotrTactics.Core.Armies;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The War of the Ring's armies and owned places on 23 September 3018 are those the user reviewed in
/// docs/war-of-the-ring/armies.md (milestone 5, tickets 22 and 26; spec, "The starting world, 23 September 3018"), read
/// from its tables, so the data and the review name the same armies with the same values.
/// </summary>
public class WarOfTheRingArmyTests
{
    private static readonly Scenario Scenario = WarOfTheRing.Scenario;

    /// <summary>
    /// The armies are the review's, in its order, which is the cast's order of factions (armies, "The armies"): it decides
    /// who takes a place when armies of allied factions could take it on the same day.
    /// </summary>
    [Fact]
    public void TheFolderHasTheReviewedArmiesInTheirOrderWithTheirValues()
    {
        Assert.Equal(
            ArmiesList.Armies.Select(a => (a.Id, a.Name, a.Faction, a.Strength, (double)a.Morale, a.Pace, a.Home, a.Leader)),
            Scenario.Armies.Select(a => (a.Id, a.Name, a.Faction, a.Strength, a.Morale, a.MarchPace, PlaceOf(a.Position), a.Leader)));
        Assert.Equal(48, Scenario.Armies.Count);
        Assert.Equal(17, Scenario.Armies.Select(a => a.Faction).Distinct().Count());
    }

    /// <summary>
    /// Every army starts at its home, and its one goal is to hold it, at weight 4 (armies, "How to read the tables"): the
    /// Ents, the Huorns and the éoreds too, until an anchor rouses them. So no army captures, and none has a capture goal
    /// on an edge place.
    /// </summary>
    [Fact]
    public void EveryArmyHoldsItsHomeAtAWeightOfFour()
    {
        Assert.All(Scenario.Armies, a => Assert.Equal(
            (a.Id, $"hold {PlaceOf(a.Position)} 4"),
            (a.Id, Assert.Single(a.Goals) is HoldPlaceGoal hold ? $"hold {hold.Place} {hold.Weight}" : $"{a.Goals[0]}")));
    }

    /// <summary>
    /// The owned places are the review's, the fortified ones and then the open ones by owner, each with its owner and
    /// fortifications. Every place of the map is in exactly one of the review's three tables, so a place the review leaves
    /// to no one has no owner.
    /// </summary>
    [Fact]
    public void TheOwnedPlacesAreTheReviewedOnesWithTheirOwnersAndFortifications()
    {
        Assert.Equal(
            ArmiesList.Fortified.Concat(ArmiesList.Open).Select(p => (p.Place, (string?)p.Owner, p.Fortifications)),
            Scenario.Places.Select(p => (p.Place, p.Owner, p.Fortifications)));
        Assert.Equal((35, 93, 49), (ArmiesList.Fortified.Count, Scenario.Places.Count, ArmiesList.Unowned.Count));

        string[] listed = [.. ArmiesList.Fortified.Concat(ArmiesList.Open).Select(p => p.Place), .. ArmiesList.Unowned];
        Assert.Equal(Scenario.Map.Places.Select(p => p.Id).Order(StringComparer.Ordinal), listed.Order(StringComparer.Ordinal));
        Assert.All(ArmiesList.Unowned, place => Assert.Null(Scenario.Places.SingleOrDefault(p => p.Place == place)?.Owner));
    }

    /// <summary>
    /// Every army's home is its own faction's, so a place no one owns can't go to the first army that ends a day there:
    /// but for the Oathbreakers' at Erech, which is Gondor's while the Dead stand there (armies, "Owned places").
    /// </summary>
    [Fact]
    public void EveryArmysHomeIsItsFactionsButErechWhichIsGondors()
    {
        Assert.All(Scenario.Armies, a => Assert.Equal(
            (a.Id, a.Id == "oathbreakers" ? "gondor" : a.Faction),
            (a.Id, Scenario.Places.Single(p => p.Place == PlaceOf(a.Position)).Owner)));
        Assert.Equal("erech", PlaceOf(Scenario.Armies.Single(a => a.Id == "oathbreakers").Position));
    }

    /// <summary>
    /// A leader is a character of the cast who starts at the army's home in a company of their own (armies, "How to read the
    /// tables"), and leads only that army.
    /// </summary>
    [Fact]
    public void EachLeaderStartsAloneAtTheirArmysHomeAndLeadsOnlyIt()
    {
        var led = Scenario.Armies.Where(a => a.Leader is not null).ToList();

        Assert.Equal(led.Select(a => a.Leader).Distinct(), led.Select(a => a.Leader));
        Assert.All(led, a =>
        {
            var company = Assert.Single(Scenario.Companies, c => c.Has(a.Leader!));
            Assert.Equal((a.Id, PlaceOf(a.Position), a.Leader), (a.Id, PlaceOf(company.Position), string.Join(' ', company.Members)));
        });
    }

    /// <summary>
    /// No two armies share an id or a name, and no army has the id of a faction, a character, a company or a place, or a
    /// company's name, so the chronicle never names two things alike (armies, "What later tickets must know").
    /// </summary>
    [Fact]
    public void EveryArmyHasAnIdAndANameOfItsOwn()
    {
        string[] armies = [.. Scenario.Armies.Select(a => a.Id)];

        Assert.Equal(armies.Distinct(), armies);
        Assert.Equal(Scenario.Armies.Select(a => a.Name).Distinct(), Scenario.Armies.Select(a => a.Name));
        Assert.Empty(armies.Intersect(Scenario.Factions.Select(f => f.Id)));
        Assert.Empty(armies.Intersect(Scenario.Characters.Select(c => c.Id)));
        Assert.Empty(armies.Intersect(Scenario.Companies.Select(c => c.Id)));
        Assert.DoesNotContain(armies, Scenario.Map.HasPlace);
        Assert.Empty(Scenario.Armies.Select(a => a.Name).Intersect(Scenario.Companies.Select(c => c.Name)));
    }

    /// <summary>
    /// Battles are fought by the values for armies and battles that Helm's Deep and Rohan and the Ents share: with them the
    /// armies give the review's trials again (armies, "What the numbers give"), and the slices' fortifications keep their
    /// meaning on the review's scale.
    /// </summary>
    [Fact]
    public void BattlesAreFoughtByTheSlicesRules()
    {
        Assert.Equal(GoldenRuns.HelmsDeep.Scenario.Battles, GoldenRuns.RohanAndTheEnts.Scenario.Battles);
        Assert.Equal(GoldenRuns.HelmsDeep.Scenario.Battles, Scenario.Battles);
    }

    private static string PlaceOf(Position position) => Assert.IsType<AtPlace>(position).Place;
}
