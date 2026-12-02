using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Domination.DominationScenario;

namespace LotrTactics.Tests.Domination;

/// <summary>
/// A dominated faction leader stays the leader, and pulls the faction toward their dominator's side each day, by the
/// scenario's <c>sway.leaderPull</c> (spec "Faction leaders", "Domination"). A captured leader still pulls nowhere. The
/// scenarios are <see cref="DominationScenario"/>s, where the king, dominated by the counsellor of the evil horde, leads
/// the realm (+80).
/// </summary>
public class DominatedLeaderTests
{
    [Fact]
    public void ADominatedLeaderStaysTheLeaderAndPullsTheirFactionTowardTheirDominatorsSide()
    {
        // Down by 10 a day from +80: to +20 on the sixth day, inside ±30, and to 0 on the last.
        var run = Run.Start(Load(Led(Json(), Realm, "king", pull: 10)), seed: 1);

        run.SimulateTick();
        Assert.Equal(70, run.DispositionOf(Realm));
        while (!run.IsOver)
        {
            run.SimulateTick();
        }

        Assert.Equal("king", run.LeaderOf(Realm));
        Assert.Equal((0, Side.Neutral), (run.DispositionOf(Realm), run.SideOfFaction(Realm)));
        Assert.Equal([new SideChange(5, Realm, TestSides.Good, Side.Neutral)], run.SideChanges);
    }

    [Fact]
    public void ACapturedLeaderStillPullsNowhere()
    {
        // The king, free of any hold, is taken by the counsellor's company on the first day, and never gets away: stealth 1
        // against perception 10, on a contest curve so steep that it leaves him no chance.
        string json = Led(Json(kingsDomination: ""), Realm, "king", pull: 10);
        json = TestScenario.Replace(json, "\"start\": \"23 September 3018\",", "\"start\": \"23 September 3018\",\n  \"contests\": { \"steepness\": 5 },");
        json = TestScenario.Replace(json, "{ \"id\": \"king\", \"name\": \"The king\"", "{ \"id\": \"king\", \"name\": \"The king\", \"ratings\": { \"stealth\": 1 }");
        json = TestScenario.Replace(json, "{ \"id\": \"counsellor\", \"name\": \"The counsellor\"", "{ \"id\": \"counsellor\", \"name\": \"The counsellor\", \"ratings\": { \"perception\": 10 }");
        var run = Run.Complete(Load(json, TestScenario.On("23 September 3018", "abduction", ChangeState("king", "subdued", byCompanyOf: "counsellor"))), seed: 1);

        Assert.Equal("counsel", run.Companies.CompanyOf("king")!.Id);
        Assert.Equal(80, run.DispositionOf(Realm));
    }

    [Fact]
    public void ALeaderFreedAtTheEndOfTheDayPullsTowardTheirOwnSideThatEvening()
    {
        // Down to +60 under the counsellor, who is moved away on the third day: the king goes free and pulls back up by
        // 10 that evening, and every evening after.
        var run = Run.Start(Load(Led(Json(), Realm, "king", pull: 10), TestScenario.On("25 September 3018", "flight", Move("counsellor", "coldwell"))), seed: 1);

        run.SimulateTicks(2);
        Assert.Equal(60, run.DispositionOf(Realm));
        run.SimulateTick();
        Assert.Equal(70, run.DispositionOf(Realm));
        run.SimulateTick();

        Assert.Equal(80, run.DispositionOf(Realm));
    }

    [Fact]
    public void AFactionPulledToNeutralAndThenToEvilUnderADominatedLeaderComesBackToGoodOnceTheLeaderIsFreed()
    {
        // Down by 40 a day from +80 under the counsellor: neutral at 0 on the second day and evil at -80 on the fourth.
        // He is moved away on the fifth day, and the freed king pulls the realm back toward the side it started on,
        // the good side, from that evening: neutral at 0 on the sixth day and good at +80 on the last.
        var run = Run.Complete(Load(Led(Json(), Realm, "king", pull: 40), TestScenario.On("27 September 3018", "flight", Move("counsellor", "coldwell"))), seed: 1);

        Assert.Equal("king", run.LeaderOf(Realm));
        Assert.Equal((80, TestSides.Good), (run.DispositionOf(Realm), run.SideOfFaction(Realm)));
        Assert.Equal(
            [
                new SideChange(1, Realm, TestSides.Good, Side.Neutral),
                new SideChange(3, Realm, Side.Neutral, TestSides.Evil),
                new SideChange(5, Realm, TestSides.Evil, Side.Neutral),
                new SideChange(7, Realm, Side.Neutral, TestSides.Good),
            ],
            run.SideChanges);
    }
}
