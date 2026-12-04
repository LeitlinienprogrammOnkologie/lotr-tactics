using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The War of the Ring's factions and characters on 23 September 3018 are those the user reviewed in
/// docs/war-of-the-ring/cast.md (milestone 5, tickets 21 and 25; spec, "The starting world, 23 September 3018"), read from
/// its tables, so the data and the review name the same people with the same values.
/// </summary>
public class WarOfTheRingCastTests
{
    private static readonly Scenario Scenario = WarOfTheRing.Scenario;

    [Fact]
    public void TheFolderHasTheReviewedFactionsInTheirOrderWithTheirSidesLeadersResistanceAndCares()
    {
        Assert.Equal(
            CastList.Factions.Select(f => (f.Id, f.Name, f.Disposition, f.Fixed, f.Leader, string.Join(' ', f.Succession), f.Resistance ?? 5, string.Join(' ', f.Cares))),
            Scenario.Factions.Select(f => (
                f.Id, f.Name, f.Dispositions.Toward(WarOfTheRing.FreePeoples), f.Fixed, f.Leader, string.Join(' ', f.LineOfSuccession), f.Resistance, string.Join(' ', f.Cares))));
        Assert.Equal(21, Scenario.Factions.Count);
    }

    /// <summary>
    /// Each character names their own faction, and none is listed by a faction (P5), so the members come out in the order of
    /// the files: the cast's order of factions. Those in no faction carry a disposition of their own.
    /// </summary>
    [Fact]
    public void EveryCharacterHasTheReviewedFactionRatingsPoolsAndGoal()
    {
        Assert.Equal(
            CastList.Characters.Select(c => (c.Id, c.Name, c.Faction, c.Disposition, string.Join('/', c.Ratings), c.Will, c.Hope, $"{c.Verb} {c.Goal}")),
            Scenario.Characters.Select(c => (
                c.Id,
                c.Name,
                Scenario.FactionOf(c.Id),
                Scenario.FactionOf(c.Id) is null ? c.Dispositions.Toward(WarOfTheRing.FreePeoples) : (int?)null,
                $"{c.Ratings.Prowess}/{c.Ratings.Stealth}/{c.Ratings.Perception}/{c.Ratings.Leadership}/{c.Ratings.Persuasion}",
                (int)c.Pools.Will,
                (int)c.Pools.Hope,
                GoalOf(c))));
        Assert.Equal(76, Scenario.Characters.Count);
        Assert.All(Scenario.Factions, f => Assert.Equal(CastList.Characters.Where(c => c.Faction == f.Id).Select(c => c.Id), f.Members));
    }

    /// <summary>
    /// Every being is in one place: each character is in one company, which stands at the place the review says. Those the
    /// review puts in no company of two or more are alone in one with their own id and name.
    /// </summary>
    [Fact]
    public void EveryoneIsInOnePlaceWhereTheReviewSaysAloneOrInTheCompanyItNames()
    {
        var named = CastList.Companies.ToDictionary(c => c.Id);
        var expected = CastList.Characters
            .Select(c => c.Company is { } company ? named[company] : new ListedCompany(c.Id, c.Name, [c.Id], c.At))
            .DistinctBy(c => c.Id)
            .Select(c => (c.Id, c.Name, string.Join(' ', c.Members), c.At));

        Assert.Equal(expected, Scenario.Companies.Select(c => (c.Id, c.Name, string.Join(' ', c.Members), PlaceOf(c))));
        Assert.All(CastList.Characters, c => Assert.Equal(c.At, PlaceOf(Assert.Single(Scenario.Companies, company => company.Has(c.Id)))));
    }

    /// <summary>
    /// Each being has one id (spec, "The starting world"), and no id names two things a reader could mix up: no two
    /// factions, characters or companies share one, nor two characters a name, no character has a faction's id or a place's,
    /// and a company has a character's id only when it is that character alone. A faction may have its home's id, as
    /// Rivendell's people have Rivendell's, as in the slices.
    /// </summary>
    [Fact]
    public void EveryIdIsUniqueAndEachBeingHasOne()
    {
        string[] factions = [.. Scenario.Factions.Select(f => f.Id)];
        string[] characters = [.. Scenario.Characters.Select(c => c.Id)];
        string[] companies = [.. Scenario.Companies.Select(c => c.Id)];

        Assert.Equal(factions.Distinct(), factions);
        Assert.Equal(characters.Distinct(), characters);
        Assert.Equal(companies.Distinct(), companies);
        Assert.Equal(Scenario.Characters.Select(c => c.Name).Distinct(), Scenario.Characters.Select(c => c.Name));
        Assert.Empty(characters.Intersect(factions));
        Assert.DoesNotContain(characters, Scenario.Map.HasPlace);
        Assert.Empty(companies.Intersect(factions));
        Assert.DoesNotContain(companies, Scenario.Map.HasPlace);
        Assert.All(
            Scenario.Companies.Where(c => characters.Contains(c.Id)),
            c => Assert.Equal([c.Id], c.Members));
    }

    /// <summary>
    /// Every goal leads somewhere: each names a place on the map that the character can reach by its routes from where they
    /// start, so no one strives for a place they can never come to.
    /// </summary>
    [Fact]
    public void EveryGoalNamesAPlaceTheCharacterCanReachFromWhereTheyStart()
    {
        Assert.All(Scenario.Characters, c =>
        {
            string from = PlaceOf(Assert.Single(Scenario.Companies, company => company.Has(c.Id)));
            string to = GoalOf(c).Split(' ')[1];
            Assert.True(Scenario.Map.TravelDaysTo(to).ContainsKey(from), $"{c.Id} can't reach '{to}' from '{from}'.");
        });
    }

    /// <summary>
    /// On the road (cast, "Companies of two or more"): the hobbits and Aragorn keep the caution and route preferences they
    /// have in the Road, Aragorn Strider's, and Gandalf, Boromir, Legolas and Gimli have a danger weight of 0.1 and no fear
    /// of hunters. Which ways their leanings take them is the month's run's to show (WarOfTheRingMonthTests).
    /// </summary>
    [Fact]
    public void TheTravellersHaveTheRoadsCautionOrADangerWeightOfOneTenth()
    {
        string[] road = ["frodo", "sam", "merry", "pippin", "aragorn"];
        Assert.All(road, id =>
        {
            var inTheRoad = GoldenRuns.Milestone.Scenario.Character(id == "aragorn" ? "strider" : id);
            Assert.Equal(CautionOf(inTheRoad), CautionOf(Scenario.Character(id)));
            Assert.Equal(inTheRoad.RoutePreferences, Scenario.Character(id).RoutePreferences);
        });

        string[] others = ["gandalf", "boromir", "legolas", "gimli"];
        Assert.All(others, id => Assert.Equal((0.1m, "", 0m, 0), CautionOf(Scenario.Character(id))));
        Assert.All(others, id => Assert.NotEmpty(Scenario.Character(id).RoutePreferences));
        Assert.All(
            Scenario.Characters.Where(c => !road.Contains(c.Id) && !others.Contains(c.Id)),
            c => Assert.Equal((0m, "", 0m, 0, 0), (c.Caution.DangerWeight, string.Join(' ', c.Caution.HunterFactions), c.Caution.HunterWeight, c.Caution.StaleAfter, c.RoutePreferences.Count)));
    }

    /// <summary>
    /// The sway, rescaled for a war of months (cast, "What later tickets must know"): what moves a faction every day, its
    /// leader's pull and each day's harm to a place it cares about, is the smallest whole step, half the slices' 2, since
    /// it acts on every day of the war and not for one week. A won argument still moves a faction 15, as in Rohan and the
    /// Ents, since an envoy argues only where the faction's leader stands, and the Entmoot's anchors count on one argument
    /// with the felling bringing the Ents in.
    /// </summary>
    [Fact]
    public void ALeaderPullsOneADayAWonArgumentMovesFifteenAndADaysHarmOne()
    {
        Assert.Equal((1, 15, 1), (Scenario.Sway.LeaderPull, Scenario.Sway.EnvoyShift, Scenario.Sway.HarmShift));
    }

    private static (decimal DangerWeight, string Hunters, decimal HunterWeight, int StaleAfter) CautionOf(Character character) =>
        (character.Caution.DangerWeight, string.Join(' ', character.Caution.HunterFactions), character.Caution.HunterWeight, character.Caution.StaleAfter);

    private static string GoalOf(Character character) =>
        Assert.Single(character.Goals) switch
        {
            ReachPlaceGoal { Weight: 1 } reach => $"reach {reach.Place}",
            HoldPlaceGoal { Weight: 1 } hold => $"hold {hold.Place}",
            var other => $"{other}",
        };

    private static string PlaceOf(Company company) => Assert.IsType<AtPlace>(company.Position).Place;
}
