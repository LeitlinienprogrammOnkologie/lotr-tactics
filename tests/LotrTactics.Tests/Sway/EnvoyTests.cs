using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using static LotrTactics.Tests.Sway.EnvoyScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// An envoy makes for wherever the leader of the faction they would sway is, and follows them (design §7, §8, spec
/// "Envoys"). The scenarios are <see cref="EnvoyScenario"/>s, on the test travel map: from Ashford, Dunmere is three days
/// through the forest, or four and a half by way of Brookend and Coldwell.
/// </summary>
public class EnvoyTests
{
    [Fact]
    public void AnEnvoyMakesForTheLeaderOfTheFactionTheyWouldSwayAndFollowsThemWhenTheyMove()
    {
        var run = Run.Complete(
            Load(
                Json([new Member("herald", West, "ashford", Sways: Woodfolk)]),
                SwayScenario.Anchor("summons", """{ "kind": "moveCharacter", "character": "elder", "place": "coldwell" }""", day: 25)),
            seed: 1);

        Assert.Equal(
            [
                "23 September 3018: The herald's company set out from Ashford for Dunmere.",
                "25 September 3018: The herald's company arrive at Dunmere.",
                "26 September 3018: The herald's company set out from Dunmere for Coldwell.",
                "27 September 3018: The herald's company arrive at Coldwell.",
            ],
            run.Chronicle.Entries.Where(e => e.Kind is "departure" or "arrival").Select(e => e.Text));
        Assert.Equal(new AtPlace("coldwell"), run.Companies.Single(c => c.Has("herald")).Position);
    }

    [Fact]
    public void AGoalToSwayAFactionWithNoLeaderLeadsNowhere()
    {
        var run = Run.Complete(Load(Json([new Member("herald", West, "ashford", Sways: Woodfolk)], woodfolkLed: false)), seed: 1);

        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Kind is "departure");
        Assert.Equal(new AtPlace("ashford"), run.Companies.Single(c => c.Has("herald")).Position);
    }

    [Fact]
    public void AnEnvoyWhoseFactionsLeaderIsKilledWithNoOneToSucceedThemStopsAtTheNextPlace()
    {
        // From Brookend the herald makes for Dunmere by way of Coldwell, but the elder is killed on the first evening.
        var run = Run.Complete(
            Load(
                Json([new Member("herald", West, "brookend", Sways: Woodfolk)]),
                SwayScenario.Anchor("felling", """{ "kind": "changeState", "character": "elder", "state": "killed", "byCompanyOf": "raider" }""")),
            seed: 1);

        Assert.Null(run.LeaderOf(Woodfolk));
        Assert.Equal(
            ["23 September 3018: The herald's company set out from Brookend for Coldwell.", "23 September 3018: The herald's company arrive at Coldwell."],
            run.Chronicle.Entries.Where(e => e.Kind is "departure" or "arrival").Select(e => e.Text));
    }

    [Fact]
    public void AnEnvoyWhoTravelsWithTheLeaderGoesWhereverTheirCompanyGoes()
    {
        // With the elder in the herald's company, the sway leads nowhere of its own, so the herald's lesser goal to reach
        // Coldwell takes the company there.
        var run = Run.Complete(
            Load(
                Json([new Member("herald", West, "dunmere", Sways: Woodfolk, Goals: """{ "kind": "reachPlace", "place": "coldwell", "weight": 0.1 }""")]),
                SwayScenario.Anchor("meeting", """{ "kind": "joinCompany", "character": "herald", "companyOf": "elder" }""")),
            seed: 1);

        var company = run.Companies.Single(c => c.Has("herald"));
        Assert.True(company.Has("elder"));
        Assert.Equal(new AtPlace("coldwell"), company.Position);
    }
}
