using LotrTactics.Core.Armies;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The cast of the milestone-2 scenario (spec "Map and scenario data"): Théoden, Éomer, Aragorn, Legolas, Gimli, Gamling,
/// Háma, Erkenbrand, Gandalf and Saruman; Isengard's army against Théoden's éoreds, the Hornburg's garrison and
/// Erkenbrand's Westfold riders; who owns the Westfold's places and how strongly each is built; and how the run ends.
/// Everything about them is scenario data drawn from the books (ADR-0005, design §13).
/// </summary>
public class HelmsDeepCastTests
{
    private static readonly Scenario Scenario = HelmsDeep.Scenario;

    private static readonly string[] IsengardsArmies = ["uruk-hai", "dunlendings"];

    private static readonly string[] RohansArmies = ["eoreds", "hornburg-garrison", "westfold-riders"];

    [Fact]
    public void RohanAndTheFreePeoplesStandOnTheGoodSideSarumanAloneForIsengardOnTheEvilAndFangornHasNoOneButTheHuorns()
    {
        Assert.Equal(
            [
                (HelmsDeep.Rohan, "Rohan", "theoden eomer gamling hama erkenbrand"),
                (HelmsDeep.FreePeoples, "The Free Peoples", "aragorn legolas gimli gandalf"),
                (HelmsDeep.Isengard, "Isengard", "saruman"),
                (HelmsDeep.Fangorn, "Fangorn", ""),
            ],
            Scenario.Factions.Select(f => (f.Id, f.Name, string.Join(' ', f.Members))));
        Assert.Equal(
            ["Théoden", "Éomer", "Aragorn", "Legolas", "Gimli", "Gamling", "Háma", "Erkenbrand", "Gandalf", "Saruman"],
            Scenario.Characters.Select(c => c.Name));
        Assert.All(Scenario.Characters.Where(c => c.Id != "saruman"), c => Assert.Equal(TestSides.Good, Scenario.SideOf(c.Id)));
        Assert.Equal(TestSides.Evil, Scenario.SideOf("saruman"));
    }

    [Fact]
    public void TheKingsCompanyRidesFromEdorasGamlingWaitsAtTheHornburgErkenbrandHoldsTheFordsAndSarumanStaysInIsengard()
    {
        Assert.Equal(
            [
                ("theoden eomer aragorn legolas gimli hama gandalf", "edoras"),
                ("gamling", "hornburg"),
                ("erkenbrand", "fords-of-isen"),
                ("saruman", "isengard"),
            ],
            Scenario.Companies.Select(c => (string.Join(' ', c.Members), Place(c.Position))));
    }

    [Fact]
    public void IsengardsArmiesOfUrukHaiAndDunlendingsMarchesFromIsengardAgainstThreeArmiesOfRohanEachWithItsLeader()
    {
        Assert.Equal(
            [
                ("uruk-hai", HelmsDeep.Isengard, "isengard", null),
                ("dunlendings", HelmsDeep.Isengard, "isengard", null),
                ("eoreds", HelmsDeep.Rohan, "edoras", "theoden"),
                ("hornburg-garrison", HelmsDeep.Rohan, "hornburg", "gamling"),
                ("westfold-riders", HelmsDeep.Rohan, "fords-of-isen", "erkenbrand"),
            ],
            Scenario.Armies.Select(a => (a.Id, a.Faction, Place(a.Position), a.Leader)));
    }

    [Fact]
    public void IsengardsArmiesNumberInTheThousandsAndFarOutnumberTheHornburgsGarrison()
    {
        int isengard = Strength(IsengardsArmies);

        Assert.InRange(isengard, 8000, 12000);
        Assert.True(isengard >= 3 * Strength(RohansArmies), $"Isengard's armies are {isengard} strong, Rohan's armies {Strength(RohansArmies)}.");
        Assert.True(isengard >= 4 * Strength(["eoreds", "hornburg-garrison"]));
    }

    [Fact]
    public void IsengardsArmiesMarchesAtTheCalibratedPaceAndTheKingsEoredsAsRidersMarchFaster()
    {
        Assert.All(IsengardsArmies, a => Assert.Equal(1m, Army(a).MarchPace));
        Assert.InRange(Army("eoreds").MarchPace, 0.5m, 0.99m);
    }

    [Fact]
    public void TheHostStrivesToTakeTheHornburgWhichTheGarrisonHoldsTheEoredsRideToProtectAndErkenbrandHoldsTheFords()
    {
        Assert.All(IsengardsArmies, a => Assert.Equal("hornburg", Assert.IsType<CapturePlaceGoal>(Assert.Single(Army(a).Goals)).Place));
        Assert.Equal("hornburg", Assert.IsType<HoldPlaceGoal>(Assert.Single(Army("hornburg-garrison").Goals)).Place);
        Assert.Equal("hornburg", Assert.IsType<ProtectPlaceGoal>(Assert.Single(Army("eoreds").Goals)).Place);
        Assert.Equal("fords-of-isen", Assert.IsType<HoldPlaceGoal>(Assert.Single(Army("westfold-riders").Goals)).Place);
    }

    [Fact]
    public void RohanOwnsTheWestfoldToTheFordsIsengardItsOwnValeAndTheHornburgIsTheStrongestPlaceOfRohan()
    {
        Assert.Equal(
            [
                ("edoras", HelmsDeep.Rohan), ("westfold", HelmsDeep.Rohan), ("helms-dike", HelmsDeep.Rohan),
                ("hornburg", HelmsDeep.Rohan), ("helms-deep", HelmsDeep.Rohan), ("fords-of-isen", HelmsDeep.Rohan),
                ("nan-curunir", HelmsDeep.Isengard), ("isengard", HelmsDeep.Isengard),
            ],
            Scenario.Places.Select(p => (p.Place, p.Owner!)));
        Assert.DoesNotContain(Scenario.Places, p => p.Place == "edge-of-fangorn");

        var rohans = Scenario.Places.Where(p => p.Owner == HelmsDeep.Rohan).ToList();
        Assert.Equal("hornburg", rohans.MaxBy(p => p.Fortifications)!.Place);
        Assert.True(Scenario.FortificationsOf("helms-deep") > Scenario.FortificationsOf("helms-dike"));
        Assert.Equal([0, 0], [Scenario.FortificationsOf("westfold"), Scenario.FortificationsOf("fords-of-isen")]);
    }

    [Fact]
    public void GandalfIsTheMightiestOfTheCastAndAragornTheBestLeaderAfterHim()
    {
        var others = Scenario.Characters.Where(c => c.Id != "gandalf").ToList();

        Assert.All(others, c => Assert.True(Scenario.Character("gandalf").Ratings.Prowess > c.Ratings.Prowess, c.Name));
        Assert.Equal(others.Max(c => c.Ratings.Leadership), Scenario.Character("aragorn").Ratings.Leadership);
    }

    [Fact]
    public void TheRunEndsWhenTheHornburgFallsToIsengardWhenIsengardsArmiesAreBrokenOrOn7March()
    {
        Assert.Collection(
            Scenario.EndConditions,
            c =>
            {
                var falls = Assert.IsType<OwnedByEndCondition>(c);
                Assert.Equal(("hornburg-falls", "hornburg", HelmsDeep.Isengard), (falls.Id, falls.Owner.Place, falls.Owner.Faction));
            },
            c =>
            {
                var holds = Assert.IsType<ArmiesBrokenEndCondition>(c);
                Assert.Equal(("hornburg-holds", HelmsDeep.Isengard), (holds.Id, holds.Faction));
            },
            c =>
            {
                var date = Assert.IsType<DateEndCondition>(c);
                Assert.Equal(("out-of-time", "7 March 3019"), (date.Id, Scenario.Calendar.Format(date.Date)));
            });
    }

    private static Army Army(string id) => Assert.Single(Scenario.Armies, a => a.Id == id);

    private static int Strength(IEnumerable<string> armies) => armies.Sum(a => Army(a).Strength);

    private static string Place(Position position) => Assert.IsType<AtPlace>(position).Place;
}
