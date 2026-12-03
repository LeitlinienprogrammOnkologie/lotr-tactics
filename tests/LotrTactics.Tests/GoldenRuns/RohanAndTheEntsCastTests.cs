using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The cast of the milestone-3 scenario on 30 February 3019 (spec "Map and scenario data"): Rohan under a dominated king,
/// a fixed Isengard and Free Peoples, and a neutral Fangorn; who leads each, who resists envoys and cares about which
/// places; where everyone starts and who argues with whom; the armies, owners and fortifications; and how the run ends.
/// Everything about them is scenario data drawn from the books (ADR-0005, design §13).
/// </summary>
public class RohanAndTheEntsCastTests
{
    private static readonly Scenario Scenario = RohanAndTheEnts.Scenario;

    private static readonly string[] IsengardsHost = ["uruk-hai", "dunlendings"];

    /// <summary>The Westfold's places Rohan owns, as in Helm's Deep.</summary>
    private static readonly string[] RohansPlaces = ["edoras", "westfold", "helms-dike", "hornburg", "helms-deep", "fords-of-isen"];

    private static readonly string[] FangornsPlaces = ["edge-of-fangorn", "derndingle", "western-eaves"];

    [Fact]
    public void RohanIsGoodAndSwayableIsengardAndTheFreePeoplesAreFixedAndFangornIsNeutral()
    {
        Assert.Equal(
            [
                (RohanAndTheEnts.Rohan, "Rohan", 80, false, TestSides.Good),
                (RohanAndTheEnts.FreePeoples, "The Free Peoples", 100, true, TestSides.Good),
                (RohanAndTheEnts.Isengard, "Isengard", -100, true, TestSides.Evil),
                (RohanAndTheEnts.Fangorn, "Fangorn", 42, false, Side.Neutral),
            ],
            Scenario.Factions.Select(f => (f.Id, f.Name, f.Dispositions.Toward(TestSides.Good), f.Fixed, Scenario.StartingSideOf(f.Id))));
    }

    [Fact]
    public void TheodenThenEomerLeadRohanSarumanLeadsIsengardTreebeardLeadsFangornAndTheFreePeoplesHaveNoLeader()
    {
        Assert.Equal(
            [
                (RohanAndTheEnts.Rohan, "theoden", "eomer"),
                (RohanAndTheEnts.FreePeoples, null, ""),
                (RohanAndTheEnts.Isengard, "saruman", ""),
                (RohanAndTheEnts.Fangorn, "treebeard", ""),
            ],
            Scenario.Factions.Select(f => (f.Id, f.Leader, string.Join(' ', f.LineOfSuccession))));

        var run = Run.Start(Scenario, seed: 1);
        Assert.Equal(["theoden", null, "saruman", "treebeard"], Scenario.Factions.Select(f => run.LeaderOf(f.Id)));
    }

    [Fact]
    public void RohanAndFangornResistEnvoysFangornTheHarderAndEachCaresAboutItsOwnLands()
    {
        Assert.Equal(
            [(RohanAndTheEnts.Rohan, 5), (RohanAndTheEnts.Fangorn, 9)],
            Scenario.Factions.Where(f => !f.Fixed).Select(f => (f.Id, f.Resistance)));
        Assert.Equal(RohansPlaces, Scenario.Faction(RohanAndTheEnts.Rohan).Cares);
        Assert.Equal(FangornsPlaces, Scenario.Faction(RohanAndTheEnts.Fangorn).Cares);
        Assert.All(Scenario.Factions.Where(f => f.Fixed), f => Assert.Empty(f.Cares));
    }

    /// <summary>The sway values ticket 14 tuned (docs/m3-tuning.md): a won argument moves a faction three times the engine's default, the felling at the eaves two-fifths of it, and the leader's pull stays at ticket 10's 2.</summary>
    [Fact]
    public void AWonArgumentMovesAFactionFifteenPointsADaysHarmTwoAndALeaderPullsTwo()
    {
        Assert.Equal((2, 15, 2), (Scenario.Sway.LeaderPull, Scenario.Sway.EnvoyShift, Scenario.Sway.HarmShift));
    }

    [Fact]
    public void TheCastStandsWhereTheBooksLeaveThemOn30February()
    {
        Assert.Equal(
            [
                (RohanAndTheEnts.Rohan, "theoden eomer gamling hama erkenbrand"),
                (RohanAndTheEnts.FreePeoples, "gandalf aragorn legolas gimli merry pippin"),
                (RohanAndTheEnts.Isengard, "saruman grima"),
                (RohanAndTheEnts.Fangorn, "treebeard"),
            ],
            Scenario.Factions.Select(f => (f.Id, string.Join(' ', f.Members))));
        Assert.Equal(
            [
                ("Treebeard", "derndingle"), ("Merry", "derndingle"), ("Pippin", "derndingle"),
                ("Gandalf", "edge-of-fangorn"), ("Aragorn", "edge-of-fangorn"), ("Legolas", "edge-of-fangorn"), ("Gimli", "edge-of-fangorn"),
                ("Éomer", "edge-of-fangorn"),
                ("Théoden", "edoras"), ("Háma", "edoras"), ("Gríma", "edoras"),
                ("Gamling", "hornburg"), ("Erkenbrand", "fords-of-isen"), ("Saruman", "isengard"),
            ],
            Scenario.Characters.Select(c => (c.Name, StartingPlaceOf(c.Id))));
    }

    [Fact]
    public void TheHobbitsTravelWithTreebeardHamaWithTheKingAndGrimaAndGandalfEachAlone()
    {
        Assert.Equal(["treebeard", "merry", "pippin"], CompanyOf("merry").Members);
        Assert.Equal(["theoden", "hama"], CompanyOf("theoden").Members);
        Assert.Equal(["grima"], CompanyOf("grima").Members);
        Assert.Equal(["gandalf"], CompanyOf("gandalf").Members);
        Assert.Equal(["eomer"], CompanyOf("eomer").Members);
    }

    [Fact]
    public void TheodenStartsDominatedByGrimaWhoArguesForIsengardAtEdorasAndTheHobbitsArgueWithTheEnts()
    {
        Assert.Equal("grima", Scenario.Character("theoden").DominatedBy);
        Assert.All(Scenario.Characters.Where(c => c.Id != "theoden"), c => Assert.Null(c.DominatedBy));

        var run = Run.Start(Scenario, seed: 1);
        Assert.Equal((CharacterState.Subdued, "grima"), (run.StateOf("theoden"), run.DominatorOf("theoden")));

        Assert.Equal(
            [("merry", RohanAndTheEnts.Fangorn), ("pippin", RohanAndTheEnts.Fangorn), ("grima", RohanAndTheEnts.Rohan)],
            Scenario.Characters.SelectMany(c => c.Goals.OfType<SwayFactionGoal>().Select(g => (c.Id, g.Faction))));
        Assert.Equal(TestSides.Good, Scenario.SideOf("merry"));
        Assert.Equal(TestSides.Evil, Scenario.SideOf("grima"));
    }

    [Fact]
    public void SarumansHostAndGarrisonHoldIsengardHisTreeFellersTheWesternEavesAndRohansTwoArmiesTheHornburgAndTheFords()
    {
        Assert.Equal(
            [
                ("uruk-hai", RohanAndTheEnts.Isengard, "isengard", null, "isengard"),
                ("dunlendings", RohanAndTheEnts.Isengard, "isengard", null, "isengard"),
                ("isengard-garrison", RohanAndTheEnts.Isengard, "isengard", null, "isengard"),
                ("tree-fellers", RohanAndTheEnts.Isengard, "western-eaves", null, "western-eaves"),
                ("hornburg-garrison", RohanAndTheEnts.Rohan, "hornburg", "gamling", "hornburg"),
                ("westfold-riders", RohanAndTheEnts.Rohan, "fords-of-isen", "erkenbrand", "fords-of-isen"),
            ],
            Scenario.Armies.Select(a => (a.Id, a.Faction, Place(a.Position), a.Leader, HeldPlace(a))));
    }

    [Fact]
    public void TheArmiesHelmsDeepAlsoFieldsStartAsTheyDoThereAndTheGarrisonAndTreeFellersAreSmallerThanTheHornburgs()
    {
        var helmsDeep = HelmsDeep.Scenario.Armies.ToDictionary(a => a.Id);
        var shared = Scenario.Armies.Where(a => helmsDeep.ContainsKey(a.Id)).ToList();

        Assert.Equal([.. IsengardsHost, "hornburg-garrison", "westfold-riders"], shared.Select(a => a.Id));
        Assert.All(shared, a => Assert.Equal((helmsDeep[a.Id].Strength, helmsDeep[a.Id].Morale), (a.Strength, a.Morale)));
        Assert.All(["isengard-garrison", "tree-fellers"], a => Assert.InRange(Army(a).Strength, 1, Army("hornburg-garrison").Strength - 1));
    }

    [Fact]
    public void RohanOwnsTheWestfoldFangornItsWoodsAndIsengardItsValeAndTheWesternEavesAndTheFortificationsAreHelmsDeeps()
    {
        Assert.Equal(
            [
                ("edge-of-fangorn", RohanAndTheEnts.Fangorn),
                ("edoras", RohanAndTheEnts.Rohan), ("westfold", RohanAndTheEnts.Rohan), ("helms-dike", RohanAndTheEnts.Rohan),
                ("hornburg", RohanAndTheEnts.Rohan), ("helms-deep", RohanAndTheEnts.Rohan), ("fords-of-isen", RohanAndTheEnts.Rohan),
                ("nan-curunir", RohanAndTheEnts.Isengard), ("isengard", RohanAndTheEnts.Isengard),
                ("derndingle", RohanAndTheEnts.Fangorn), ("western-eaves", RohanAndTheEnts.Isengard),
            ],
            Scenario.Places.Select(p => (p.Place, p.Owner!)));
        Assert.All(HelmsDeep.Scenario.Map.Places, p => Assert.Equal(HelmsDeep.Scenario.FortificationsOf(p.Id), Scenario.FortificationsOf(p.Id)));
        Assert.All(["derndingle", "western-eaves"], p => Assert.Equal(0, Scenario.FortificationsOf(p)));
    }

    [Fact]
    public void NoArmyOfRohanStandsWithGrimaAndNoGoodArmyStandsOnFangornsLands()
    {
        Assert.DoesNotContain(Scenario.Armies, a => a.Faction == RohanAndTheEnts.Rohan && Place(a.Position) == StartingPlaceOf("grima"));
        Assert.DoesNotContain(
            Scenario.Armies,
            a => Scenario.StartingSideOf(a.Faction) == TestSides.Good && FangornsPlaces.Contains(Place(a.Position)));
    }

    [Fact]
    public void TheRunEndsWhenTheHornburgFallsToIsengardWhenIsengardsArmiesAreBrokenOrOn7March()
    {
        Assert.Collection(
            Scenario.EndConditions,
            c =>
            {
                var falls = Assert.IsType<OwnedByEndCondition>(c);
                Assert.Equal(("hornburg-falls", "hornburg", RohanAndTheEnts.Isengard), (falls.Id, falls.Owner.Place, falls.Owner.Faction));
            },
            c =>
            {
                var broken = Assert.IsType<ArmiesBrokenEndCondition>(c);
                Assert.Equal(("isengard-broken", RohanAndTheEnts.Isengard), (broken.Id, broken.Faction));
            },
            c =>
            {
                var date = Assert.IsType<DateEndCondition>(c);
                Assert.Equal(("out-of-time", "7 March 3019"), (date.Id, Scenario.Calendar.Format(date.Date)));
            });
        Assert.Equal(new FateRules(Budget: 12, new PercentagePrice(CostPer10Points: 1)), Scenario.Fate);
    }

    private static Company CompanyOf(string character) => Assert.Single(Scenario.Companies, c => c.Members.Contains(character));

    private static string StartingPlaceOf(string character) => Place(CompanyOf(character).Position);

    private static Army Army(string id) => Assert.Single(Scenario.Armies, a => a.Id == id);

    /// <summary>The place of an army's one goal, which must be to hold it (milestone 2's lesson: one place goal an army).</summary>
    private static string HeldPlace(Army army) => Assert.IsType<HoldPlaceGoal>(Assert.Single(army.Goals)).Place;

    private static string Place(Position position) => Assert.IsType<AtPlace>(position).Place;
}
