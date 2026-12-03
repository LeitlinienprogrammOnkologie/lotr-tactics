using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// How the week goes before any anchor plays a part (spec "Map and scenario data", "Further Notes"): the factions are
/// swayed by harm, envoys and their leaders alone. Saruman's tree-fellers harm the western eaves and Merry and Pippin argue
/// at Derndingle, and the Entmoot is a real question: neither alone brings Fangorn into the war in most runs, together
/// they do in most but not all. Gríma holds the king and argues at Edoras, and with no Gandalf to answer him he takes Rohan
/// out of the war; and with no word from Saruman his host stays in Isengard. The scenario is played with its anchors
/// taken out, so later anchors leave these checks as they are. The values are ticket 14's (docs/m3-tuning.md).
/// </summary>
public class RohanAndTheEntsWithoutAnchorsTests
{
    private const int Runs = 300;

    private static readonly Scenario WithoutAnchors = RohanAndTheEnts.Scenario with { Anchors = [] };

    private static readonly int HarmShift = WithoutAnchors.Sway.HarmShift;

    private static readonly int Start = WithoutAnchors.Faction(RohanAndTheEnts.Fangorn).Dispositions.Toward(TestSides.Good);

    private static readonly Scenario HobbitsSilent = WithoutAnchors with
    {
        Characters = [.. WithoutAnchors.Characters.Select(c => c.Id is "merry" or "pippin" ? c with { Goals = [] } : c)],
    };

    private static readonly Scenario NoFellers = WithoutAnchors with { Armies = [.. WithoutAnchors.Armies.Where(a => a.Id != "tree-fellers")] };

    [Fact]
    public void TogetherTheTreeFellersHarmAndTheHobbitsContestsBringFangornToTheGoodSideInMostRunsButNotAll()
    {
        int good = 0, by2March = 0;
        for (ulong seed = 1; seed <= Runs; seed++)
        {
            var run = Run.Complete(WithoutAnchors, seed);
            good += run.SideOfFaction(RohanAndTheEnts.Fangorn) == TestSides.Good ? 1 : 0;
            by2March += run.SideChanges.Any(c => c.Faction == RohanAndTheEnts.Fangorn && c.To == TestSides.Good && c.Tick <= 2) ? 1 : 0;
        }

        Assert.InRange(good, Runs * 0.7, Runs * 0.9);
        Assert.True(by2March >= Runs * 0.35, $"Fangorn joined the good side by 2 March in {by2March} of {Runs} runs.");
    }

    [Fact]
    public void WithNoHobbitArguingTheTreeFellersAloneMoveFangornTowardsGoodByTheHarmShiftEachDayButNeverBringItToTheGoodSide()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(HobbitsSilent, seed);
            for (int day = 1; !run.IsOver; day++)
            {
                run.SimulateTick();
                Assert.Equal(Start + (day * HarmShift), run.DispositionOf(RohanAndTheEnts.Fangorn));
            }

            Assert.Equal(("7 March 3019", Side.Neutral), (RohanAndTheEnts.DateOf(run.Tick), run.SideOfFaction(RohanAndTheEnts.Fangorn)));
            Assert.DoesNotContain(run.SideChanges, c => c.Faction == RohanAndTheEnts.Fangorn);
        }
    }

    [Fact]
    public void WithNoTreeFellersEachWonArgumentMovesFangornByTheEnvoyShiftButTheHobbitsAloneBringItInFarLessOftenThanWithTheFelling()
    {
        int alone = 0, together = 0;
        for (ulong seed = 1; seed <= Runs; seed++)
        {
            var run = Run.Complete(NoFellers, seed);
            int moved = run.DispositionOf(RohanAndTheEnts.Fangorn) - Start;
            bool good = run.SideOfFaction(RohanAndTheEnts.Fangorn) == TestSides.Good;
            Assert.True(good || moved % WithoutAnchors.Sway.EnvoyShift == 0, $"Seed {seed}: Fangorn moved {moved}.");
            alone += good ? 1 : 0;
            together += Run.Complete(WithoutAnchors, seed).SideOfFaction(RohanAndTheEnts.Fangorn) == TestSides.Good ? 1 : 0;
        }

        // One winning argument and the felling bring the Ents in; without the felling it takes two.
        Assert.True(alone <= Runs * 0.6, $"The hobbits alone brought Fangorn to the good side in {alone} of {Runs} runs.");
        Assert.True(together >= alone + (Runs * 0.2), $"Together they did in {together} runs, alone in {alone}.");
    }

    [Fact]
    public void TheodenStaysDominatedByGrimaAndWithNoGandalfToAnswerHimGrimasCounselTakesRohanOutOfTheWar()
    {
        int dominated = 0, neutral = 0, evil = 0;
        for (ulong seed = 1; seed <= Runs; seed++)
        {
            var run = Run.Complete(WithoutAnchors, seed);
            dominated += run.StateOf("theoden") == CharacterState.Subdued && run.DominatorOf("theoden") == "grima" ? 1 : 0;
            neutral += run.SideOfFaction(RohanAndTheEnts.Rohan) == Side.Neutral ? 1 : 0;
            evil += run.SideOfFaction(RohanAndTheEnts.Rohan) == TestSides.Evil ? 1 : 0;
        }

        Assert.Equal((Runs, 0), (dominated, evil));
        Assert.True(neutral >= Runs * 0.9, $"Rohan ended neutral in {neutral} of {Runs} runs.");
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
