using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Snapshots;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using DominationScenario = LotrTactics.Tests.Domination.DominationScenario;
using SuccessionScenario = LotrTactics.Tests.Factions.SuccessionScenario;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// A run's state as plain data for the viewer (ADR-0004, amendment of December 2026; design §11): the tokens on the map,
/// the anchor panel and the time controls' tick and date. The run is the milestone-2 golden run with placements at seed 1
/// after its first day (<see cref="HelmsDeepFateGoldenRunTests"/>), on 3 March 3019: the Westfold riders are routed at the
/// Fords of Isen, which Isengard has taken, Erkenbrand has drawn aside into the Westfold, and the éoreds are on the road
/// to the Westfold.
/// </summary>
public class RunSnapshotTests
{
    /// <summary>The inputs of the golden run with placements (<see cref="HelmsDeepFateGoldenRunTests"/>).</summary>
    internal static IReadOnlyList<FateInput> Fate => HelmsDeepFateGoldenRunTests.Golden.Fate;

    /// <summary>The golden run with placements, after its first day.</summary>
    internal static Run AfterTheFirstDay()
    {
        var run = Run.Start(HelmsDeep.Scenario, seed: 1, Fate);
        run.SimulateTick();
        return run;
    }

    private static string NameOf(string anchor) => HelmsDeep.Scenario.Anchors.Single(a => a.Id == anchor).Name;

    [Fact]
    public void ASnapshotHoldsTheTickTheDateAndNoEndingWhileTheRunGoesOn()
    {
        var snapshot = AfterTheFirstDay().Snapshot();

        Assert.Equal((1, "3 March 3019", (string?)null), (snapshot.Tick, snapshot.Date, snapshot.EndedBy));
    }

    [Fact]
    public void ASnapshotHoldsEveryArmyInTheRunWithItsFactionStrengthMoraleLeaderAndWhereItStands()
    {
        var run = AfterTheFirstDay();

        var armies = run.Snapshot().Armies;

        // The Westfold riders were routed on the first day, so they are no longer in the run.
        Assert.Equal(["uruk-hai", "dunlendings", "eoreds", "hornburg-garrison"], armies.Select(a => a.Id));
        var eoreds = armies[2];
        Assert.Equal(
            ("Théoden's éoreds", "rohan", 1000, 90.0, (string?)"theoden"),
            (eoreds.Name, eoreds.Faction, eoreds.Strength, eoreds.Morale, eoreds.Leader));
        // The road from Edoras to the Westfold is 1.7 travel days, which riders with a march pace of 0.75 take in 1.275.
        Assert.Equal(new OnRouteSnapshot("edoras-westfold", "edoras", "westfold", DaysTravelled: 1, RouteDays: 1.275m), eoreds.Position);
        var urukHai = armies[0];
        Assert.Equal(("isengard", (string?)null), (urukHai.Faction, urukHai.Leader));
        Assert.Equal(new AtPlaceSnapshot("fords-of-isen"), urukHai.Position);
        Assert.Equal(run.Armies.Select(a => (a.Strength, a.Morale)), armies.Select(a => (a.Strength, a.Morale)));
    }

    [Fact]
    public void ASnapshotHoldsEveryCompanyWithItsMembersAndWhereItStandsInItsOwnTravelDays()
    {
        var companies = AfterTheFirstDay().Snapshot().Companies;

        Assert.Equivalent(
            new CompanySnapshot[]
            {
                new(
                    "kings-company",
                    "Théoden's company",
                    ["theoden", "eomer", "aragorn", "legolas", "gimli", "hama", "gandalf"],
                    // Marching with the éoreds: one day of the army's 1.275 is 1 / 0.75 of the road's own 1.7 travel days.
                    new OnRouteSnapshot("edoras-westfold", "edoras", "westfold", DaysTravelled: 1 / 0.75m, RouteDays: 1.7m)),
                new("gamlings-company", "Gamling", ["gamling"], new AtPlaceSnapshot("hornburg")),
                new("erkenbrands-company", "Erkenbrand", ["erkenbrand"], new AtPlaceSnapshot("westfold")),
                new("sarumans-company", "Saruman", ["saruman"], new AtPlaceSnapshot("isengard")),
            },
            companies,
            strict: true);
    }

    [Fact]
    public void ASnapshotHoldsTheOwnerOfEveryPlaceOnTheMap()
    {
        var places = AfterTheFirstDay().Snapshot().Places;

        Assert.Equal(HelmsDeep.Scenario.Map.Places.Select(p => p.Id), places.Select(p => p.Id));
        Assert.Equal("isengard", Assert.Single(places, p => p.Id == "fords-of-isen").Owner);
        Assert.Equal("rohan", Assert.Single(places, p => p.Id == "hornburg").Owner);
        Assert.Null(Assert.Single(places, p => p.Id == "edge-of-fangorn").Owner);
    }

    [Fact]
    public void ASnapshotHoldsTheFortificationsOfEveryPlaceOnTheMap()
    {
        var run = AfterTheFirstDay();

        var places = run.Snapshot().Places;

        Assert.Equal(4, Assert.Single(places, p => p.Id == "hornburg").Fortifications);
        Assert.Equal(0, Assert.Single(places, p => p.Id == "westfold").Fortifications);
        Assert.Equal(HelmsDeep.Scenario.Map.Places.Select(p => run.FortificationsOf(p.Id)), places.Select(p => p.Fortifications));
    }

    [Fact]
    public void ASnapshotHoldsEveryFactionWithItsSideDispositionAndLeaderInTheScenariosOrder()
    {
        var factions = AfterTheFirstDay().Snapshot().Factions;

        // Helm's Deep names no leaders, and nothing in it moves a disposition.
        Assert.Equivalent(
            new[]
            {
                TwoSided("rohan", "Rohan", "good", disposition: 100, leader: null),
                TwoSided("free-peoples", "The Free Peoples", "good", disposition: 100, leader: null),
                TwoSided("isengard", "Isengard", "evil", disposition: -100, leader: null),
                TwoSided("fangorn", "Fangorn", "good", disposition: 100, leader: null),
            },
            factions,
            strict: true);
    }

    [Fact]
    public void ASnapshotHoldsEachFactionsDispositionAndSideAsTheRunMovesThem()
    {
        // The king, dominated by the counsellor of the evil horde, leads the realm (+80) and pulls it down by 10 a day:
        // to +70 on the first evening, and inside ±30 on the sixth, where the realm falls back to neutral.
        var run = Run.Start(DominationScenario.Load(DominationScenario.Led(DominationScenario.Json(), "realm", "king", pull: 10)), seed: 1);
        Assert.Equivalent(TwoSided("realm", "The realm", "good", disposition: 80, leader: "king"), run.Snapshot().Factions[0], strict: true);

        run.SimulateTick();
        Assert.Equivalent(TwoSided("realm", "The realm", "good", disposition: 70, leader: "king"), run.Snapshot().Factions[0], strict: true);

        run.SimulateTicks(5);
        Assert.Equivalent(TwoSided("realm", "The realm", "neutral", disposition: 20, leader: "king"), run.Snapshot().Factions[0], strict: true);
        Assert.Equivalent(
            new[]
            {
                TwoSided("horde", "The horde", "evil", disposition: -80, leader: null),
                TwoSided("woods", "The woods", "neutral", disposition: 40, leader: null),
            },
            run.Snapshot().Factions.Skip(1).ToArray(),
            strict: true);
    }

    /// <summary>
    /// A faction's snapshot in a scenario of two sides, good and evil, hostile to each other: its disposition toward the
    /// good side is <paramref name="disposition"/>, and toward the evil side its negative.
    /// </summary>
    private static FactionSnapshot TwoSided(string id, string name, string side, int disposition, string? leader) =>
        new(id, name, side, disposition, [new DispositionSnapshot("good", disposition), new DispositionSnapshot("evil", -disposition)], leader);

    [Fact]
    public void ASnapshotHoldsEachFactionsLeaderAsTheLineOfSuccessionGoesOn()
    {
        // The king is killed on 25 September and the heir takes over that evening.
        var run = Run.Start(
            SuccessionScenario.Load(
                SuccessionScenario.Json(),
                TestScenario.On("25 September 3018", "regicide", SuccessionScenario.Kill("king"))),
            seed: 1);
        run.SimulateTicks(2);
        Assert.Equal(["king", "villain", "warden"], run.Snapshot().Factions.Select(f => f.Leader));

        run.SimulateTick();

        Assert.Equal(["heir", "villain", "warden"], run.Snapshot().Factions.Select(f => f.Leader));
    }

    [Fact]
    public void ASnapshotNamesTheDominatorOfADominatedCharacterUntilTheyGoFree()
    {
        // The counsellor holds the king at Ashford until an anchor moves him away on 25 September, and the king goes free
        // that evening.
        var run = Run.Start(
            DominationScenario.Load(
                DominationScenario.Json(),
                TestScenario.On("25 September 3018", "flight", DominationScenario.Move("counsellor", "coldwell"))),
            seed: 1);
        run.SimulateTicks(2);
        Assert.Equal(
            [
                ("king", CharacterState.Subdued, (string?)"counsellor"),
                ("guard", CharacterState.Active, null),
                ("counsellor", CharacterState.Active, null),
                ("warden", CharacterState.Active, null),
            ],
            run.Snapshot().Characters.Select(c => (c.Id, c.State, c.DominatedBy)));

        run.SimulateTick();

        var king = run.Snapshot().Characters[0];
        Assert.Equal((CharacterState.Active, (string?)null), (king.State, king.DominatedBy));
    }

    [Fact]
    public void ASnapshotHoldsTheFactionEveryCharacterIsInNow()
    {
        var characters = AfterTheFirstDay().Snapshot().Characters;

        Assert.Equal("rohan", Assert.Single(characters, c => c.Id == "theoden").Faction);
        Assert.Equal("free-peoples", Assert.Single(characters, c => c.Id == "gandalf").Faction);
        Assert.Equal("isengard", Assert.Single(characters, c => c.Id == "saruman").Faction);
    }

    [Fact]
    public void ASnapshotHoldsEveryCharactersStateAndPools()
    {
        // On the first evening Théoden is killed and Éomer loses 40 of his 85 hope.
        var scenario = HelmsDeep.Scenario with
        {
            Anchors =
            [
                new Anchor(
                    "theoden-falls",
                    "Théoden falls",
                    Probability: 1,
                    [new DateWindow(From: null, To: null)],
                    [new ChangeState("theoden", CharacterState.Killed), new AdjustPool("eomer", Pool.Hope, -40)],
                    ChronicleTemplate.Parse("{date}: Théoden falls.", "date")),
            ],
        };
        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();

        var characters = run.Snapshot().Characters;

        Assert.Equal(scenario.Characters.Select(c => (c.Id, c.Name)), characters.Select(c => (c.Id, c.Name)));
        Assert.Equal(CharacterState.Killed, Assert.Single(characters, c => c.Id == "theoden").State);
        var eomer = Assert.Single(characters, c => c.Id == "eomer");
        Assert.Equal(CharacterState.Active, eomer.State);
        Assert.InRange(eomer.Hope, 0, 45);
        Assert.Equal(
            scenario.Characters.Select(c => (run.StateOf(c.Id), run.PoolsOf(c.Id).Will, run.PoolsOf(c.Id).Hope)),
            characters.Select(c => (c.State, c.Will, c.Hope)));
    }

    [Fact]
    public void ASnapshotHoldsEveryCharactersRatings()
    {
        var characters = AfterTheFirstDay().Snapshot().Characters;

        Assert.Equal(
            HelmsDeep.Scenario.Characters.Select(c => c.Ratings),
            characters.Select(c => new Ratings(c.Ratings.Prowess, c.Ratings.Stealth, c.Ratings.Perception, c.Ratings.Leadership, c.Ratings.Persuasion)));
        Assert.Contains(characters, c => c.Ratings != new RatingsSnapshot(5, 5, 5, 5, 5));
    }

    [Fact]
    public void ASnapshotHoldsTheNamesOfTheItemsEachCharacterHoldsNow()
    {
        // Frodo starts with the One Ring; at Crickhollow, by an anchor, Sam has it from him.
        var scenario = Milestone.Scenario with
        {
            Anchors =
            [
                new Anchor(
                    "sam-takes-it",
                    "Sam takes the Ring",
                    Probability: 1,
                    [new DateWindow(From: null, To: null)],
                    [new TransferItem("one-ring", "sam", ByForce: true)],
                    ChronicleTemplate.Parse("{date}: Sam takes the Ring.", "date")),
            ],
        };
        var run = Run.Start(scenario, seed: 1);

        Assert.Equal(["the One Ring"], Assert.Single(run.Snapshot().Characters, c => c.Id == "frodo").Items);
        Assert.Empty(Assert.Single(run.Snapshot().Characters, c => c.Id == "sam").Items);

        run.SimulateTick();

        Assert.Empty(Assert.Single(run.Snapshot().Characters, c => c.Id == "frodo").Items);
        Assert.Equal(["the One Ring"], Assert.Single(run.Snapshot().Characters, c => c.Id == "sam").Items);
    }

    [Fact]
    public void TheAnchorPanelHoldsEveryAnchorWithWhetherItRolledAndFiredTheProbabilityItWouldRollAtNowAndThePlacementsOnIt()
    {
        var anchors = AfterTheFirstDay().Snapshot().Anchors;

        Assert.Equivalent(
            new AnchorSnapshot[]
            {
                // Rolled and fired on the first day, at its own probability.
                new("second-battle-of-the-fords", "The second battle of the Fords of Isen", RolledOn: 0, Fired: true, Probability: 0.95, []),
                new("gandalf-seeks-erkenbrand", "Gandalf leaves the king to seek Erkenbrand", RolledOn: null, Fired: false, Probability: 0.95, []),
                // 50 points down, placed this morning, stand on it.
                new(
                    "huorns-gather",
                    NameOf("huorns-gather"),
                    RolledOn: null,
                    Fired: false,
                    Probability: 0.45,
                    [new PlacementSnapshot(Shift: -50, Tick: 1, Cost: 5, PlacementState.Standing, SettledOn: null)])
                {
                    Withdrawal = new WithdrawalSnapshot(Returns: 5, Loses: 0),
                },
                // Fate's 10 points come on the fourth day, so they do not count yet. It can't roll before 4 March, the third day.
                new(
                    "dawn-at-the-hornburg",
                    NameOf("dawn-at-the-hornburg"),
                    RolledOn: null,
                    Fired: false,
                    Probability: 0.95,
                    [new PlacementSnapshot(Shift: +10, Tick: 3, Cost: 1, PlacementState.Pending, SettledOn: null)])
                {
                    Opens = 2,
                },
                // Nor can the host be swallowed before the dawn has come.
                new("huorns-swallow-the-host", "The Huorns swallow the broken host", RolledOn: null, Fired: false, Probability: 0.95, [])
                {
                    Opens = 2,
                },
                // Fate's 30 points were taken back this morning, so it would roll at its own 2%.
                new(
                    "hornburg-stormed",
                    NameOf("hornburg-stormed"),
                    RolledOn: null,
                    Fired: false,
                    Probability: 0.02,
                    [new PlacementSnapshot(Shift: +30, Tick: 0, Cost: 3, PlacementState.Refunded, SettledOn: 1)]),
            },
            anchors,
            strict: true);
    }

    [Fact]
    public void AnAnchorThatHasRolledShowsTheProbabilityItRolledAtAndThePlacementsSpentOnIt()
    {
        var run = Run.Complete(HelmsDeep.Scenario, seed: 1, Fate);

        var huorns = Assert.Single(run.Snapshot().Anchors, a => a.Id == "huorns-gather");

        // The Huorns rolled at 45% on the second day and did not come (HelmsDeepFateGoldenRunTests).
        Assert.Equal((1, false, 0.45), (huorns.RolledOn, huorns.Fired, huorns.Probability));
        Assert.Equal([new PlacementSnapshot(Shift: -50, Tick: 1, Cost: 5, PlacementState.Spent, SettledOn: 1)], huorns.Placements);
    }

    [Fact]
    public void ASnapshotHoldsFatesAccount()
    {
        var fate = AfterTheFirstDay().Snapshot().Fate;

        // A budget of 12; 3 refunded; 5 standing on the Huorns, so 7 free.
        Assert.Equal(new FateSnapshot(Budget: 12, Free: 7, Spent: 0, Refunded: 3, Locked: 0), fate);
    }

    [Fact]
    public void ASnapshotOfARunThatIsOverHoldsItsEnding()
    {
        var run = Run.Complete(HelmsDeep.Scenario, seed: 1, Fate);

        var snapshot = run.Snapshot();

        Assert.Equal((run.Tick, run.EndedBy), (snapshot.Tick, snapshot.EndedBy));
        Assert.NotNull(snapshot.EndedBy);
    }
}
