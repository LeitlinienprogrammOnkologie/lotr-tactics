using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// How the week goes before any anchor plays a part (spec "Map and scenario data"): the factions are swayed by harm, envoys
/// and their leaders alone. Saruman's tree-fellers harm the western eaves and Merry and Pippin argue at Derndingle, which
/// together bring Fangorn to the good side; Gríma holds the king and argues at Edoras, and Rohan drifts towards evil but
/// mostly stays good; and with no word from Saruman his host stays in Isengard. The scenario is played with its anchors
/// taken out, so later anchors leave these checks as they are.
/// </summary>
public class RohanAndTheEntsWithoutAnchorsTests
{
    private const int Runs = 300;

    private static readonly Scenario WithoutAnchors = RohanAndTheEnts.Scenario with { Anchors = [] };

    private static readonly int HarmShift = WithoutAnchors.Sway.HarmShift;

    [Fact]
    public void InMostRunsTheTreeFellersHarmAndTheHobbitsContestsBringFangornToTheGoodSideBy2March()
    {
        int good = 0, by2March = 0;
        for (ulong seed = 1; seed <= Runs; seed++)
        {
            var run = Run.Complete(WithoutAnchors, seed);
            good += run.SideOfFaction(RohanAndTheEnts.Fangorn) == Side.Good ? 1 : 0;
            by2March += run.SideChanges.Any(c => c.Faction == RohanAndTheEnts.Fangorn && c.To == Side.Good && c.Tick <= 2) ? 1 : 0;
        }

        Assert.True(good >= Runs * 0.8, $"Fangorn ended on the good side in {good} of {Runs} runs.");
        Assert.True(by2March >= Runs * 0.8, $"Fangorn joined the good side by 2 March in {by2March} of {Runs} runs.");
    }

    [Fact]
    public void WithNoHobbitArguingTheTreeFellersAloneMoveFangornTowardsGoodByTheHarmShiftEachDayAndBringItToTheGoodSideOn3March()
    {
        var hobbitsSilent = WithoutAnchors with
        {
            Characters = [.. WithoutAnchors.Characters.Select(c => c.Id is "merry" or "pippin" ? c with { Goals = [] } : c)],
        };

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(hobbitsSilent, seed);
            for (int day = 1; day <= 3; day++)
            {
                run.SimulateTick();
                Assert.Equal(40 + (day * HarmShift), run.DispositionOf(RohanAndTheEnts.Fangorn));
            }

            run.SimulateTick();
            var joined = Assert.Single(run.SideChanges, c => c.Faction == RohanAndTheEnts.Fangorn);
            Assert.Equal(("3 March 3019", Side.Good), (RohanAndTheEnts.DateOf(joined.Tick), joined.To));
        }
    }

    [Fact]
    public void WithNoTreeFellersTheHobbitsContestsAloneMoveFangornTowardsGoodInMostRuns()
    {
        var noFellers = WithoutAnchors with { Armies = [.. WithoutAnchors.Armies.Where(a => a.Id != "tree-fellers")] };

        int moved = 0;
        for (ulong seed = 1; seed <= Runs; seed++)
        {
            var run = Run.Start(noFellers, seed);
            run.SimulateTicks(3);
            moved += run.DispositionOf(RohanAndTheEnts.Fangorn) > 40 ? 1 : 0;
        }

        Assert.True(moved >= Runs * 0.8, $"By the end of 2 March, the hobbits had moved Fangorn in {moved} of {Runs} runs.");
    }

    [Fact]
    public void TheodenStaysDominatedByGrimaAndRohanDriftsTowardsEvilButStaysOnTheGoodSideInMostRuns()
    {
        int dominated = 0, drifted = 0, good = 0;
        for (ulong seed = 1; seed <= Runs; seed++)
        {
            var run = Run.Complete(WithoutAnchors, seed);
            dominated += run.StateOf("theoden") == CharacterState.Subdued && run.DominatorOf("theoden") == "grima" ? 1 : 0;
            drifted += run.DispositionOf(RohanAndTheEnts.Rohan) < 80 ? 1 : 0;
            good += run.SideOfFaction(RohanAndTheEnts.Rohan) == Side.Good ? 1 : 0;
        }

        Assert.Equal((Runs, Runs), (dominated, drifted));
        Assert.True(good > Runs / 2, $"Rohan ended on the good side in {good} of {Runs} runs.");
    }

    [Fact]
    public void WithNoWordFromSarumanHisHostStaysInIsengardAndHisTreeFellersAtTheWesternEaves()
    {
        int stayed = 0;
        for (ulong seed = 1; seed <= Runs; seed++)
        {
            var run = Run.Start(WithoutAnchors, seed);
            bool home = true;
            while (!run.IsOver)
            {
                run.SimulateTick();
                home &= run.Armies.Where(a => a.Faction == RohanAndTheEnts.Isengard)
                    .All(a => a.Position == new AtPlace(a.Id == "tree-fellers" ? "western-eaves" : "isengard"));
            }

            stayed += home ? 1 : 0;
        }

        Assert.True(stayed >= Runs * 0.8, $"Isengard's armies stayed where they started in {stayed} of {Runs} runs.");
    }
}
