using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Domination.DominationScenario;

namespace LotrTactics.Tests.Domination;

/// <summary>
/// A dominated character can't lead an army, and stays where they are when their company marches with one (spec
/// "Domination"). The scenarios are <see cref="DominationScenario"/>s, where the king starts dominated by the counsellor
/// at Ashford, travelling in the court with his guard, and the realm fields the household, 100 strong at morale 80, at
/// Ashford, making for Coldwell.
/// </summary>
public class DominatedArmyLeaderTests
{
    [Fact]
    public void ADominatedArmyLeadersArmyGoesOnLeaderlessWithTheUsualMoraleLoss()
    {
        var run = Run.Start(Load(WithHousehold(Json(), "king")), seed: 1);

        run.SimulateTick();

        var household = run.Armies.Single();
        Assert.Equal((null, 60.0), (household.Leader, household.Morale));
        Assert.IsType<OnRoute>(household.Position);
        Assert.Equal(new AtPlace("ashford"), run.Companies.CompanyOf("king")!.Position);
        Assert.Equal(
            "23 September 3018: The household go on without The king.",
            Assert.Single(run.Chronicle.Entries, e => e.Kind == "armyLeaderless").Text);
    }

    [Fact]
    public void TheyStayBehindAloneWhenTheirCompanyMarchesWithAnArmy()
    {
        var run = Run.Start(Load(WithHousehold(Json(), "guard")), seed: 1);

        run.SimulateTick();

        var household = run.Armies.Single();
        Assert.Equal("guard", household.Leader);
        var court = run.Companies.Single(c => c.Id == "court");
        Assert.Equal(["guard"], court.Members);
        Assert.Equal(household.Position, court.Position);
        Assert.Equal(["king"], run.Companies.CompanyOf("king")!.Members);
        Assert.Equal(new AtPlace("ashford"), run.Companies.CompanyOf("king")!.Position);
        Assert.Equal((CharacterState.Subdued, "counsellor"), (run.StateOf("king"), run.DominatorOf("king")));
    }

    [Fact]
    public void TheyStayBehindWhenAnAnchorRaisesAnArmyUnderSomeoneInTheirCompanyElsewhere()
    {
        // The guard is raised to lead the household at Brookend on the first day; the king stays at Ashford.
        string army = """{ "id": "household", "name": "The household", "faction": "realm", "strength": 100, "morale": 80, "at": "brookend", "leader": "guard" }""";
        var run = Run.Start(Load(Json(), TestScenario.On("23 September 3018", "muster", $$"""{ "kind": "addArmy", "army": {{army}} }""")), seed: 1);

        run.SimulateTick();

        Assert.Equal(new AtPlace("brookend"), run.Companies.Single(c => c.Id == "court").Position);
        Assert.Equal(new AtPlace("ashford"), run.Companies.CompanyOf("king")!.Position);
    }

    /// <summary><paramref name="json"/> in which the realm fields the household, led by <paramref name="leader"/>.</summary>
    private static string WithHousehold(string json, string leader) =>
        TestScenario.Replace(json, "\"endConditions\": [", $"\"armies\": [{Household(leader)}],\n  \"endConditions\": [");

    private static string Household(string leader) =>
        $$"""{ "id": "household", "name": "The household", "faction": "realm", "strength": 100, "morale": 80, "at": "ashford", "leader": "{{leader}}", "goals": [ { "kind": "reachPlace", "place": "coldwell", "weight": 1 } ] }""";
}
