using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// How the war in the Westfold goes before any anchor plays a part (spec "Map and scenario data"): armies and companies
/// decide on their goals and their faction's beliefs alone (ADR-0002), and the canonical march still comes out of them.
/// </summary>
public class HelmsDeepMarchTests
{
    private const int Runs = 300;

    /// <summary>The Westfold beyond the Fords of Isen, from the road's fork to the Deep.</summary>
    private static readonly string[] Westfold = ["westfold", "helms-dike", "hornburg", "helms-deep"];

    [Fact]
    public void InMostRunsIsengardsHostMarchesOnTheWestfoldAndTheKingsCompanyMakesForTheHornburg()
    {
        int isengardInTheWestfold = 0, kingAtTheHornburg = 0, both = 0;

        for (ulong seed = 1; seed <= Runs; seed++)
        {
            var run = Run.Start(HelmsDeep.Scenario, seed);
            bool isengard = false, king = false;
            while (!run.IsOver)
            {
                run.SimulateTick();
                isengard |= run.Armies.Any(a => a.Faction == HelmsDeep.Isengard && a.Position is AtPlace at && Westfold.Contains(at.Place));
                king |= run.Companies.Any(c => c.Members.Contains("theoden") && c.Position == new AtPlace("hornburg"));
            }

            isengardInTheWestfold += isengard ? 1 : 0;
            kingAtTheHornburg += king ? 1 : 0;
            both += isengard && king ? 1 : 0;
        }

        Assert.True(both >= Runs * 0.8, $"Of {Runs} runs, Isengard's armies reached the Westfold in {isengardInTheWestfold}, the king the Hornburg in {kingAtTheHornburg}, both in {both}.");
    }

    [Fact]
    public void TheKingsEoredsAndIsengardsHostBothComeToTheHornburgOn3MarchAsAppendixBHasIt()
    {
        var run = Run.Start(HelmsDeep.Scenario, seed: 1);

        run.SimulateTicks(2);

        Assert.Equal("4 March 3019", HelmsDeep.Scenario.Calendar.Format(run.Date));
        Assert.All(
            run.Armies.Where(a => a.Id is "uruk-hai" or "dunlendings" or "eoreds"),
            a => Assert.Equal(new AtPlace("hornburg"), a.Position));
        Assert.Contains(run.Chronicle.Entries, e => e.Text.StartsWith("3 March 3019: ", StringComparison.Ordinal) && e.Text.Contains("siege begins", StringComparison.Ordinal));
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text == "2 March 3019: Théoden's éoreds come to Hornburg.");
    }
}
