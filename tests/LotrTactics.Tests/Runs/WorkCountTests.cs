using LotrTactics.Core;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Decisions;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Scenarios;
using LotrTactics.Tests.Sway;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// The core's count of its own work (design §12, §15; spec "Cost"): what a run has done so far to simulate its days, on
/// scenarios small enough to count by hand.
/// </summary>
public class WorkCountTests
{
    [Fact]
    public void ARunThatHasSimulatedNothingHasDoneNoWork()
    {
        var run = Run.Start(TestScenario.Load(TestScenario.TravelJson(walkerGoes: "brookend"), TestScenario.TravelMap), seed: 1);

        Assert.Equal(new WorkCounts(), run.Work);
    }

    /// <summary>
    /// The walker is a day and a half from Brookend, with a goal there, and the friend has no goal. How far apart places
    /// are is worked out once, with the map, so a character who weighs routes by their travel days alone searches nothing.
    /// </summary>
    [Fact]
    public void AGoalWithAPlaceToMakeForCostsNoSearchOfTheMap()
    {
        var run = Run.Start(TestScenario.Load(TestScenario.TravelJson(walkerGoes: "brookend"), TestScenario.TravelMap), seed: 1);

        run.SimulateTick();     // decides at Ashford, and sets out

        Assert.Equal((1, 0, 0), (run.Work.Decisions, run.Work.PathsSearched, run.Work.PlacesReached));
    }

    /// <summary>The same walker, who comes to Brookend halfway through the second day, where their one goal leads.</summary>
    [Fact]
    public void ACompanyAlreadyWhereItsGoalsLeadHasNothingToDecide()
    {
        var run = Run.Start(TestScenario.Load(TestScenario.TravelJson(walkerGoes: "brookend"), TestScenario.TravelMap), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal(1, run.Work.Decisions);
    }

    /// <summary>
    /// The riders hold Ashford and the raiders Dunmere, far from each other, so that neither has seen the other and there is
    /// no danger to weigh. Both are where their goals lead, and the scouts have none.
    /// </summary>
    [Fact]
    public void AnArmyAlreadyWhereItsGoalsLeadHasNothingToDecideWhileItKnowsOfNoDanger()
    {
        string json = ArmyScenario.Json(
            armies: [ArmyScenario.Army("riders", "west", "ashford"), ArmyScenario.Army("raiders", "east", "dunmere")],
            scouts: new ArmyScenario.Scouts("west", "ashford"));
        var run = Run.Start(ArmyScenario.Load(json), seed: 1);

        run.SimulateTick();

        Assert.Equal(0, run.Work.Decisions);
    }

    /// <summary>
    /// The riders would hold Ashford, which is theirs, and would reach Dunmere too, but not as much. They weigh the two on the first day, and
    /// stay. Nothing they go on changes on the next two.
    /// </summary>
    [Fact]
    public void AnArmyThatStaysDecidesAgainOnlyWhenSomethingItGoesOnHasChanged()
    {
        string json = TestScenario.Replace(
            ArmyScenario.Json(armies: [ArmyScenario.Army("riders", "west", "ashford", goes: "dunmere")], places: [ArmyScenario.Place("ashford", "west")]),
            "\"place\": \"dunmere\", \"weight\": 1 }",
            "\"place\": \"dunmere\", \"weight\": 1 }, { \"kind\": \"holdPlace\", \"place\": \"ashford\", \"weight\": 5 }");
        var run = Run.Start(ArmyScenario.Load(json), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal(1, run.Work.Decisions);
        Assert.Equal(new AtPlace("ashford"), run.Armies[0].Position);
    }

    /// <summary>
    /// The raiders are on their way from Dunmere to Ashford, and the riders there see them each day, and they the riders, which
    /// compares their sides twice a day. On the second day the riders know of the raiders, and ask whether they are hostile. On
    /// the third they have seen them come no stronger for the same place, so they have the same to fear.
    /// </summary>
    [Fact]
    public void AnArmySeenAgainMakingForTheSamePlaceIsNoNewThreat()
    {
        string json = ArmyScenario.Json(
            armies: [ArmyScenario.Army("riders", "west", "ashford", goes: "ashford"), ArmyScenario.Army("raiders", "east", "dunmere", marchPace: 3, goes: "ashford")],
            reach: 5);
        var run = Run.Start(ArmyScenario.Load(json), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal(new AtPlace("ashford"), run.Armies[0].Position);
        Assert.Equal((2 * 3) + 1, run.Work.SidesCompared);
    }

    /// <summary>
    /// The same walker, who weighs the danger on each route too, sets out from Ashford for Coldwell, and decides again at
    /// Brookend on the second day. The cheapest ways are their own, but without hunters they follow from the scenario alone and
    /// are worked out once for all its runs, as travel days are.
    /// </summary>
    [Fact]
    public void ACautiousCharactersGoalCostsNoSearchOfTheMapWithNoHuntersAbout()
    {
        string json = TestScenario.Replace(
            TestScenario.TravelJson(walkerGoes: "coldwell"), "\"id\": \"walker\",", "\"id\": \"walker\", \"caution\": { \"dangerWeight\": 1 },");
        var run = Run.Start(TestScenario.Load(json, TestScenario.TravelMap), seed: 1);

        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((2, 0, 0), (run.Work.Decisions, run.Work.PathsSearched, run.Work.PlacesReached));
    }

    /// <summary>
    /// The scout passed the rider at Midway, so on the third day, at the Fork, the walker's way to Town has a hunter near it.
    /// The search from Town goes by the Outpost, Greenwood, the Fork and Midway to Home, the furthest they could go from the
    /// Fork.
    /// </summary>
    [Fact]
    public void AHunterBelievedOnACautiousCharactersWayCostsASearchOfTheMap()
    {
        var run = Run.Start(WaryScenario.Load(WaryScenario.Json(ridersAt: "midway", scoutAt: "fork", scoutGoes: "outpost", hunters: WaryScenario.HuntersOf())), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        Assert.Equal(new AtPlace("midway"), run.BeliefsOf(WaryScenario.Travellers).WhereIs("rider")?.Position);
        Assert.Equal((0, 0), (run.Work.PathsSearched, run.Work.PlacesReached));
        run.SimulateTick();

        Assert.Equal((1, 6), (run.Work.PathsSearched, run.Work.PlacesReached));
    }

    /// <summary>The same walker at the Fork, but the scout found the rider at the Outpost, beyond Town.</summary>
    [Fact]
    public void AHunterBelievedElsewhereCostsACautiousCharacterNoSearchOfTheMap()
    {
        var run = Run.Start(WaryScenario.Load(WaryScenario.Json(scoutAt: "town", scoutGoes: "outpost", hunters: WaryScenario.HuntersOf())), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal(new AtPlace("outpost"), run.BeliefsOf(WaryScenario.Travellers).WhereIs("rider")?.Position);
        Assert.Equal((0, 0), (run.Work.PathsSearched, run.Work.PlacesReached));
    }

    /// <summary>The walkers and the loner are two companies that stay at the far ends of the map.</summary>
    [Fact]
    public void CompaniesThatStandFarApartAreNotCheckedAgainstEachOther()
    {
        var run = Run.Start(TestScenario.Load(TestScenario.TravelJson(walkerGoes: null, withLoner: true), TestScenario.TravelMap), seed: 1);

        run.SimulateTick();

        Assert.Equal(0, run.Work.PairsChecked);
    }

    /// <summary>
    /// A company and an army stand at Ashford. They look for each other every day, but who is there is found once for both, and
    /// is the same on the second day. The other army stands alone at Dunmere.
    /// </summary>
    [Fact]
    public void WhoStandsAtAPlaceIsCheckedOnceForAllThereWhetherCompaniesOrArmiesWhileNoOneComesOrGoes()
    {
        string json = ArmyScenario.Json(
            armies: [ArmyScenario.Army("riders", "west", "ashford"), ArmyScenario.Army("raiders", "east", "dunmere")],
            scouts: new ArmyScenario.Scouts("west", "ashford"));
        var run = Run.Start(ArmyScenario.Load(json), seed: 1);

        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal(1, run.Work.PairsChecked);
    }

    /// <summary>
    /// The riders march from Ashford for Dunmere, three days off. They and the scouts at Ashford are checked against each
    /// other, and so are they and the raiders at Dunmere, though no one is seen: the reach is 0.
    /// </summary>
    [Fact]
    public void ThoseOnARouteAreCheckedAgainstThoseAtTheEndsOfIt()
    {
        string json = ArmyScenario.Json(
            armies: [ArmyScenario.Army("riders", "west", "ashford", goes: "dunmere"), ArmyScenario.Army("raiders", "east", "dunmere")],
            scouts: new ArmyScenario.Scouts("west", "ashford"));
        var run = Run.Start(ArmyScenario.Load(json), seed: 1);

        run.SimulateTick();

        Assert.Equal(4, run.Work.PairsChecked);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("sight", StringComparison.Ordinal));
    }

    /// <summary>
    /// The riders and the guards stand at Ashford for the same side, so neither needs to ask whether the other is an enemy as it
    /// looks around. There is no battle to ask about, there or at Dunmere, where the raiders stand alone.
    /// </summary>
    [Fact]
    public void WhereArmiesOfOneSideStandNoSidesAreCompared()
    {
        string json = ArmyScenario.Json(
            armies:
            [
                ArmyScenario.Army("riders", "west", "ashford"), ArmyScenario.Army("guards", "west", "ashford"),
                ArmyScenario.Army("raiders", "east", "dunmere"),
            ]);
        var run = Run.Start(ArmyScenario.Load(json), seed: 1);

        run.SimulateTick();

        Assert.Equal(0, run.Work.SidesCompared);
    }

    /// <summary>
    /// One anchor rolls on the first day and the other a month on, so there is nothing left to consider until then. Neither
    /// needs anyone at the place where the one company stays.
    /// </summary>
    [Fact]
    public void AnAnchorIsConsideredAtTheEndOfEachDayFromItsFirstDateUntilItHasRolled()
    {
        var scenario = TestScenario.Load(
            TestScenario.TravelJson(walkerGoes: null),
            TestScenario.TravelMap,
            TestScenario.On("23 September 3018", "first"),
            TestScenario.On("23 October 3018", "second"));
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();
        Assert.Equal(1, run.Work.AnchorsConsidered);

        run.SimulateTick();
        Assert.Equal(1, run.Work.AnchorsConsidered);
    }

    /// <summary>
    /// The anchor needs the loner, who stays at Dunmere, at Ashford, where the walker and the friend are. It is considered at
    /// the end of the day, but for neither company as it stands at its place: no one it needs is at Ashford.
    /// </summary>
    [Fact]
    public void AnAnchorIsNotConsideredForACompanyWithNoOneItNeeds()
    {
        string needsTheLoner = EffectScenario.Anchor(
            "meeting", "", """{ "kind": "atPlace", "characters": ["loner"], "place": "ashford" }""");
        var scenario = TestScenario.Load(TestScenario.TravelJson(walkerGoes: null, withLoner: true), TestScenario.TravelMap, needsTheLoner);
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal(1, run.Work.AnchorsConsidered);
    }

    /// <summary>
    /// The anchor needs the walker at Ashford, where they are, from the second day on. It isn't considered on the first, neither
    /// as they stand there about to choose their way nor at the end of the day.
    /// </summary>
    [Fact]
    public void AnAnchorIsNotConsideredForACompanyBeforeItsFirstDate()
    {
        string needsTheWalker = EffectScenario.Anchor(
            "meeting", "", """{ "kind": "atPlace", "characters": ["walker"], "place": "ashford" }, { "kind": "dateWindow", "from": "24 September 3018" }""");
        var run = Run.Start(TestScenario.Load(TestScenario.TravelJson(walkerGoes: null), TestScenario.TravelMap, needsTheWalker), seed: 1);

        run.SimulateTick();

        Assert.Equal(0, run.Work.AnchorsConsidered);
    }

    /// <summary>
    /// The walker and the friend wait at Ashford for the loner, who stays at Dunmere, so the anchor never rolls. It is
    /// considered as the walkers stand at Ashford about to choose their way, and at the end of the day, but not as the loner
    /// stands at Dunmere.
    /// </summary>
    [Fact]
    public void AnAnchorIsConsideredForACompanyThatStandsWhereItNeedsSomeone()
    {
        string needsAllAtAshford = EffectScenario.Anchor(
            "meeting", "", """{ "kind": "atPlace", "characters": ["walker", "loner"], "place": "ashford" }""");
        var scenario = TestScenario.Load(TestScenario.TravelJson(walkerGoes: null, withLoner: true), TestScenario.TravelMap, needsAllAtAshford);
        var run = Run.Start(scenario, seed: 1);

        run.SimulateTick();

        Assert.Equal(2, run.Work.AnchorsConsidered);
    }

    /// <summary>
    /// The walker holds the trinket at Ashford, with the friend, whose will is full, so that nothing pulls them. The rider
    /// could be pulled, but waits at Coldwell, two and a half days off, beyond the lure's range.
    /// </summary>
    [Fact]
    public void ALureIsNotWeighedForThoseBeyondItsRange()
    {
        var run = Run.Start(LuredScenario(ridersAt: "coldwell", range: 2.4), seed: 1);

        run.SimulateTick();

        Assert.Equal((0, 0), (run.Work.LuresWeighed, run.Work.PathsSearched));
    }

    /// <summary>The rider is within the range, and no companion of the walker's who could try to take the trinket.</summary>
    [Fact]
    public void ALureIsWeighedOnceADayForEachCharacterItDrawsFromAfar()
    {
        var run = Run.Start(LuredScenario(ridersAt: "coldwell", range: 2.5), seed: 1);

        run.SimulateTick();

        Assert.Equal(1, run.Work.LuresWeighed);
    }

    /// <summary>The friend's will is low too: what they feel is weighed for where they go, and for whether they take the trinket.</summary>
    [Fact]
    public void ALureIsWeighedOnceMoreADayForACompanionOfTheHolder()
    {
        var run = Run.Start(LuredScenario(ridersAt: "coldwell", range: 2.4, friendsWill: 99), seed: 1);

        run.SimulateTick();

        Assert.Equal(2, run.Work.LuresWeighed);
    }

    /// <summary>
    /// The rider, whom nothing pulls, spots the walkers at Ashford and wants nothing of them. Whether they do is decided
    /// without weighing again what draws the champion from afar, which was weighed for where they go.
    /// </summary>
    [Fact]
    public void ALureIsNotWeighedForThoseWhoMeetNoOneWhenOthersMeet()
    {
        string json = LureScenario.WithItems(
            EncounterScenario.Json(walker: new Stats(Stealth: 1), rider: new Stats(Perception: 10), riderHunts: null, champion: new Stats(), guardAt: "coldwell"),
            WillScenario.Item("trinket", holder: "walker", LureScenario.Lure(strength: 4, range: 2.5)));
        var run = Run.Start(EncounterScenario.Load(WillScenario.WithPools(json, "champion", "\"will\": 50")), seed: 1);

        run.SimulateTick();

        Assert.Contains(run.Chronicle.Entries, e => e.Text.Contains("The riders spot The walkers", StringComparison.Ordinal));
        Assert.Equal(1, run.Work.LuresWeighed);
    }

    /// <summary>
    /// The walkers and the loner stay where they are, and no one's state or side changes. Who is in play on each side is found
    /// out on the first day, and no one is held, dominated or an envoy, or has a pool that could fail them. With no one in
    /// sight, no one needs to know which factions a company searches for.
    /// </summary>
    [Fact]
    public void WhatIsFoundOutAboutCharactersIsKeptWhileNothingChangesIt()
    {
        var run = Run.Start(TestScenario.Load(TestScenario.TravelJson(walkerGoes: null, withLoner: true), TestScenario.TravelMap), seed: 1);

        run.SimulateTick();
        long checkedOnce = run.Work.CharactersChecked;
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((0, checkedOnce), (run.Work.FactionsWorkedOut, run.Work.CharactersChecked));
    }

    /// <summary>
    /// The friend leaves the walker, so the companies' members change and there is one more company. Keeping them in order
    /// looks only at those two, so it takes no more looking through companies with the loner's at Dunmere than without it.
    /// All are looked at once in either case, to find the walker's.
    /// </summary>
    [Fact]
    public void ACompanysNewMembersCostNoLookAtTheOtherCompanies()
    {
        long Looks(bool withLoner, string effects)
        {
            string json = TestScenario.TravelJson(walkerGoes: null, withLoner: withLoner);
            string parting = EffectScenario.Anchor("parting", effects, """{ "kind": "atPlace", "characters": ["walker"], "place": "ashford" }""");
            var run = Run.Start(TestScenario.Load(json, TestScenario.TravelMap, parting), seed: 1);
            run.SimulateTick();
            return run.Work.LookedThrough;
        }

        const string friendLeaves = """{ "kind": "leaveCompany", "character": "friend" }""";
        long alone = Looks(withLoner: false, friendLeaves) - Looks(withLoner: false, "");

        Assert.Equal(alone, Looks(withLoner: true, friendLeaves) - Looks(withLoner: true, ""));
    }

    /// <summary>The walkers and the riders, who are hostile, look for each other at Ashford every day, each with a draw.</summary>
    [Fact]
    public void AnIdIsHashedOnceForAllItsDraws()
    {
        var run = Run.Start(EncounterScenario.Load(EncounterScenario.Json(riderHunts: null)), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal(2, run.Work.IdsHashed);
    }

    /// <summary>
    /// The same walkers and riders, whose factions, best perception and weakest stealth every search needs. Their members stay
    /// as they are.
    /// </summary>
    [Fact]
    public void ACompanysFactionsAndRatingsAreWorkedOutOnceWhileItsMembersAreTheSame()
    {
        var run = Run.Start(EncounterScenario.Load(EncounterScenario.Json(riderHunts: null)), seed: 1);

        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((2, 2), (run.Work.FactionsWorkedOut, run.Work.RatingsWorkedOut));
    }

    /// <summary>The warden pulls the West from +95 to +100 on the first day, and can pull it no further on the next two.</summary>
    [Fact]
    public void AFactionThatAMoveWouldLeaveWhereItIsHasNothingWorkedOut()
    {
        string json = SwayScenario.WithSway(SwayScenario.Led(SwayScenario.Json(west: 95), SwayScenario.West), "\"leaderPull\": 5");
        var run = Run.Start(SwayScenario.Load(json), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((100, 1), (run.DispositionOf(SwayScenario.West), run.Work.DispositionsWorkedOut));
    }

    /// <summary>The same walkers and riders, whose ratings are all alike, so that every search has the same chance.</summary>
    [Fact]
    public void AContestsChanceIsWorkedOutOnceForRatingsAsFarApart()
    {
        var run = Run.Start(EncounterScenario.Load(EncounterScenario.Json(riderHunts: null)), seed: 1);

        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal(1, run.Work.ChancesWorkedOut);
    }

    /// <summary>
    /// The raiders, the riders and the guards stand at Ashford. The East sees two armies there and the West one, with both of
    /// its own.
    /// </summary>
    [Fact]
    public void AFactionsBeliefsAreMadeAnewOnceForAllItSeesOnADay()
    {
        string json = ArmyScenario.Json(
            armies:
            [
                ArmyScenario.Army("riders", "west", "ashford"), ArmyScenario.Army("guards", "west", "ashford"),
                ArmyScenario.Army("raiders", "east", "ashford"),
            ]);
        var run = Run.Start(ArmyScenario.Load(json), seed: 1);

        run.SimulateTick();

        Assert.Equal((1, 2), (run.BeliefsOf("west").Armies.Count, run.BeliefsOf("east").Armies.Count));
        Assert.Equal(2, run.Work.BeliefsRevised);
    }

    /// <summary>
    /// The horde hold Brookend, which no one owns, and take it on the first day. Each day the place is looked at once, for
    /// whom they put at risk there, and on the first again, for whether they take it. No army comes or goes after that.
    /// </summary>
    [Fact]
    public void APlaceWhereNoArmyHasComeOrGoneIsNotLookedAtAgainForWhoTakesIt()
    {
        var run = Run.Start(SwayScenario.Load(SwayScenario.Json(armies: [ArmyScenario.Army("horde", SwayScenario.East, "brookend")])), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((SwayScenario.East, 3 + 1), (run.OwnerOf("brookend"), run.Work.PlacesChecked));
    }

    /// <summary>
    /// The horde hold Brookend, which the West cares about, and harm it each day, which moves it away from their side and so
    /// toward its own. They take it on the first. The third day is like the second, with no battle, capture or army coming or
    /// going, so what harms the West is known. Besides, the place is looked at once each day for whom they put at risk there,
    /// and once for whether they take it.
    /// </summary>
    [Fact]
    public void WhatHarmsAFactionIsNotLookedAtAgainWhileItsPlacesStayAsTheyWere()
    {
        string json = SwayScenario.Json(
            cares: [(SwayScenario.West, ["brookend"])], armies: [ArmyScenario.Army("horde", SwayScenario.East, "brookend")]);
        var run = Run.Start(SwayScenario.Load(json), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((80 + (3 * 5), 2 + 3 + 1), (run.DispositionOf(SwayScenario.West), run.Work.PlacesChecked));
    }

    /// <summary>
    /// The warden, who pulls the West toward the side it started on, moves it on the first day, from +95 to +100, and no further
    /// on the next two. Which side it is on then is worked out once, and which it started on is known.
    /// </summary>
    [Fact]
    public void WhichSideAFactionStartedOnIsNotWorkedOutAgainForItsLeadersPull()
    {
        string json = SwayScenario.WithSway(SwayScenario.Led(SwayScenario.Json(west: 95), SwayScenario.West), "\"leaderPull\": 5");
        var run = Run.Start(SwayScenario.Load(json), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((100, 1), (run.DispositionOf(SwayScenario.West), run.Work.SidesWorkedOut));
    }

    /// <summary>
    /// The warden's pull moves the West to +100 on the first day and is found to move it no further on the second. No one leads
    /// the East or the Woodfolk, so nothing pulls them on the first. Nothing changes on the third.
    /// </summary>
    [Fact]
    public void ALeadersPullThatMovesNothingIsNotWeighedAgainWhileNothingChangesIt()
    {
        string json = SwayScenario.WithSway(SwayScenario.Led(SwayScenario.Json(west: 95), SwayScenario.West), "\"leaderPull\": 5");
        var run = Run.Start(SwayScenario.Load(json), seed: 1);

        run.SimulateTick();
        Assert.Equal((100, 3), (run.DispositionOf(SwayScenario.West), run.Work.PullsWeighed));

        run.SimulateTick();
        Assert.Equal(3 + 1, run.Work.PullsWeighed);

        run.SimulateTick();
        Assert.Equal(3 + 1, run.Work.PullsWeighed);
    }

    /// <summary>
    /// The warden and the raider lead their factions. No one's state changes until the raider is killed on the second day. Both
    /// leaders are looked at then, and for who is still in play, the warden for the good side and all three characters for the
    /// evil one.
    /// </summary>
    [Fact]
    public void WhetherAFactionsLeaderIsToBeSucceededIsOnlyCheckedOnceAStateHasChanged()
    {
        string json = SwayScenario.Led(SwayScenario.Json(), SwayScenario.West, SwayScenario.East);
        var run = Run.Start(
            SwayScenario.Load(json, SwayScenario.Anchor("the-raider-falls", """{ "kind": "changeState", "character": "raider", "state": "killed", "byCompanyOf": "warden" }""", day: 24)), seed: 1);

        run.SimulateTick();
        Assert.Equal(0, run.Work.CharactersChecked);

        run.SimulateTick();
        Assert.Equal((null, 2 + 1 + 3), (run.LeaderOf(SwayScenario.East), run.Work.CharactersChecked));

        run.SimulateTick();
        Assert.Equal(2 + 1 + 3, run.Work.CharactersChecked);
    }

    /// <summary>
    /// The warden, the raider and the elder want nothing, so each takes a turn to travel on the first day and is at rest from
    /// then on, until on the third day's evening the elder, who is the last, is told to make for Coldwell.
    /// </summary>
    [Fact]
    public void ACompanyAtRestTakesNoTurnUntilSomethingDisturbsIt()
    {
        string goals = """{ "kind": "rewriteGoals", "character": "elder", "goals": [{ "kind": "reachPlace", "place": "coldwell", "weight": 1 }] }""";
        var run = Run.Start(SwayScenario.Load(SwayScenario.Json(), SwayScenario.Anchor("summons", goals, day: 25)), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();
        Assert.Equal(3, run.Work.TurnsTaken);

        run.SimulateTick();
        Assert.Equal((new AtPlace("ashford"), new AtPlace("coldwell"), 4), (run.Companies[0].Position, run.Companies[1].Position, run.Work.TurnsTaken));
        Assert.IsType<OnRoute>(run.Companies[2].Position);
    }

    /// <summary>
    /// The warden, the raider and the elder are each alone somewhere, want nothing and lead no one, so that on the second day no
    /// rule looks for any of them.
    /// </summary>
    [Fact]
    public void CompaniesAtRestWithNoOneNearAreNotLookedThrough()
    {
        var run = Run.Start(SwayScenario.Load(SwayScenario.Json()), seed: 1);
        run.SimulateTick();
        long first = run.Work.LookedThrough;

        run.SimulateTick();

        Assert.Equal(first, run.Work.LookedThrough);
    }

    /// <summary>The riders and the guards of the West both set out from Ashford on the first day, and only the West knows of either.</summary>
    [Fact]
    public void EntriesKnownToTheSameFactionsShareOneListOfThem()
    {
        string json = ArmyScenario.Json(
            armies: [ArmyScenario.Army("riders", "west", "ashford", goes: "coldwell"), ArmyScenario.Army("guards", "west", "ashford", goes: "coldwell")]);
        var run = Run.Start(ArmyScenario.Load(json), seed: 1);

        run.SimulateTick();

        Assert.Equal(
            ["23 September 3018: The riders march from Ashford for Brookend.", "23 September 3018: The guards march from Ashford for Brookend."],
            run.Chronicle.Entries.Where(e => e.KnownTo.SequenceEqual(["west"])).Select(e => e.Text));
        Assert.Equal(1, run.Work.KnowersListed);
    }

    /// <summary>
    /// The warden and the raider are both at Ashford, and search for each other every day. On the second the Woodfolk join the
    /// good side, which changes nothing in how well either searches or hides.
    /// </summary>
    [Fact]
    public void RatingsAreNotWorkedOutAgainWhenAFactionChangesSide()
    {
        string json = TestScenario.Replace(SwayScenario.Json(), "\"members\": [\"raider\"], \"at\": \"coldwell\"", "\"members\": [\"raider\"], \"at\": \"ashford\"");
        var run = Run.Start(SwayScenario.Load(json, SwayScenario.Anchor("woodfolk-join", SwayScenario.Shift(SwayScenario.Woodfolk, 40), day: 24)), seed: 1);

        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();

        Assert.Equal((1, 2), (run.SideChanges.Count, run.Work.RatingsWorkedOut));
    }

    /// <summary>
    /// The riders and the raiders fight at Ashford, where the king is at risk. On the second day, none of them breaks and he comes
    /// through. Looked through are, for whom the armies put at risk, the king's company and the two armies, and for the round, the
    /// two armies, the king's company, and each army again as the round changes it. The West and the East are compared by the
    /// two armies and the king as they search, the raiders doing so for each of the other two, twice for the king's risk, to
    /// find that there is one and who brings it, and four times for the battle: whether there is one, who strikes whom, whether
    /// there still is one after the round, and whether there is one at the end of the day.
    /// </summary>
    [Fact]
    public void ThoseAtABattleAreLookedThroughAndComparedOnceForTheRound()
    {
        string json = LeaderScenario.JsonWithPeople(
            [ArmyScenario.Army("riders", "west", "ashford", strength: 1000, morale: 100), ArmyScenario.Army("raiders", "east", "ashford", strength: 1000, morale: 100)],
            [new LeaderScenario.Person("king", "west", "ashford", Prowess: 10)]);
        var run = Run.Start(LeaderScenario.Load(json), seed: 1);
        run.SimulateTick();
        var first = run.Work;

        run.SimulateTick();

        Assert.Equal((1 + 2 + 2 + 1 + 2, 4 + 2 + 4), (run.Work.LookedThrough - first.LookedThrough, run.Work.SidesCompared - first.SidesCompared));
        Assert.Equal((2, 1), (run.Armies.Count, run.Companies.Count));
    }

    /// <summary>
    /// The king leads the riders, who stay at Ashford. Whether he still does follows from who travels with whom, the armies and
    /// their leaders, and the characters' states and sides, so on the second day, with none of them changed, his company is only
    /// looked at to see that it stands where the riders do, after the marches and after the battles, and whether it is at risk
    /// from armies there.
    /// </summary>
    [Fact]
    public void WhoLeadsAnArmyIsNotFoundOutAgainWhileNothingChangesIt()
    {
        string json = LeaderScenario.JsonWithPeople(
            [LeaderScenario.Led(ArmyScenario.Army("riders", "west", "ashford"), "king")],
            [new LeaderScenario.Person("king", "west", "ashford")]);
        var run = Run.Start(LeaderScenario.Load(json), seed: 1);
        run.SimulateTick();
        long first = run.Work.LookedThrough;

        run.SimulateTick();

        Assert.Equal(3, run.Work.LookedThrough - first);
    }

    /// <summary>
    /// The watch at the Crossroads sees the walker arrive on the first day, and the riders come there. On the fourth, the sighting
    /// has been stale for a day, so the riders search within three days of the Crossroads. From the nearest to the furthest, the
    /// other places are 1, 1, 1, 2, 2, 3 and 30 days from it, and the furthest within reach is found by halves: the fourth, the
    /// sixth and the seventh are looked at.
    /// </summary>
    [Fact]
    public void HowFarASearchReachesIsFoundWithoutLookingAtEveryPlaceWithinIt()
    {
        var run = Run.Start(
            HuntScenario.Load(HuntScenario.Json(
                walkerAt: "northfield", walkerGoes: "farhaven", walkerStealth: 1, watchAt: "crossroads", staleAfter: 2, searchWidening: 3)),
            seed: 1);
        run.SimulateTick();
        run.SimulateTick();
        run.SimulateTick();
        Assert.Equal(new AtPlace("crossroads"), run.BeliefsOf(HuntScenario.Hunters).WhereIs("walker")?.Position);
        Assert.Equal((new AtPlace("crossroads"), 0), (run.Companies.Single(c => c.Id == "riders").Position, run.Work.PlacesMeasured));

        run.SimulateTick();

        Assert.Equal(3, run.Work.PlacesMeasured);
    }

    [Fact]
    public void ReadingARunAddsNoWork()
    {
        var run = Run.Start(LuredScenario(ridersAt: "coldwell", range: 1), seed: 1);
        run.SimulateTick();
        var simulated = run.Work;

        Assert.Empty(run.LureGoalsOf("rider"));

        Assert.Equal(simulated, run.Work);
    }

    private static Scenario LuredScenario(string ridersAt, double range, int friendsWill = 100)
    {
        string json = LureScenario.WithItems(
            EncounterScenario.Json(friend: new Stats(), ridersAt: ridersAt, riderHunts: null, huntersDisposition: 100),
            WillScenario.Item("trinket", holder: "walker", LureScenario.Lure(strength: 4, range)));
        json = WillScenario.WithPools(json, "rider", "\"will\": 50");
        return EncounterScenario.Load(WillScenario.WithPools(json, "friend", $"\"will\": {friendsWill}"));
    }
}
