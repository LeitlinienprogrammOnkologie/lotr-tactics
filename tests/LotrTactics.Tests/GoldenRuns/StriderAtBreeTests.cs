using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Strider at Bree: he waits there and, if the anchor fires, joins the hobbits' company when they get there and guides
/// them on to Rivendell, off the Road where he can. Everything about him is scenario data (ADR-0005);
/// <c>EngineContentTests</c> keeps his name out of the core.
/// </summary>
public class StriderAtBreeTests
{
    private const string AnchorId = "strider-joins-at-bree";

    private static readonly Scenario Scenario = Milestone.Scenario;

    [Fact]
    public void StriderWaitsAloneAtBreeAndJoinsFrodosCompanyAsItsGuideToRivendellWhenFrodoAndHeAreBothThere()
    {
        var strider = Assert.Single(Scenario.Companies, c => c.Members.Contains("strider"));
        Assert.Equal(["strider"], strider.Members);
        Assert.Equal(new AtPlace("bree"), strider.Position);
        Assert.Equal([new ReachPlaceGoal("bree", 1)], Scenario.Character("strider").Goals);

        var anchor = Assert.Single(Scenario.Anchors, a => a.Id == AnchorId);
        var at = Assert.IsType<CharactersAtPlace>(Assert.Single(anchor.Preconditions));
        Assert.Equal(["frodo", "strider"], at.Characters);
        Assert.Equal("bree", at.Place);
        Assert.Collection(
            anchor.Effects,
            e => Assert.Equal(new JoinCompany("strider", CompanyOf: "frodo"), e),
            e =>
            {
                var rewrite = Assert.IsType<RewriteGoals>(e);
                Assert.Equal("strider", rewrite.Character);
                var guide = Assert.IsType<ReachPlaceGoal>(Assert.Single(rewrite.Goals));
                Assert.Equal("rivendell", guide.Place);
                Assert.True(guide.Weight > Scenario.Character("frodo").Goals.Sum(g => g.Weight), "As guide, Strider's word outweighs any one hobbit's.");
            });
        Assert.InRange(anchor.Probability, 0.5, 1);
    }

    [Fact]
    public void TheAnchorRollsOnTheDayFrodoReachesBreeWhileStriderIsThereAndStriderJoinsHimOnlyWhereItFires()
    {
        var anchor = Assert.Single(Scenario.Anchors, a => a.Id == AnchorId);
        string joining = anchor.Template.Text.Replace("{date}: ", "", StringComparison.Ordinal);

        var runs = Enumerable.Range(1, 500).Select(seed => Milestone.PlayUntilRolled(AnchorId, (ulong)seed)).ToList();

        foreach (var run in runs)
        {
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                // Frodo never came to Bree, taken on the way, or Strider was no longer there to meet him.
                Assert.True(run.IsOver);
                Assert.DoesNotContain(Milestone.Texts(run), t => t == joining);
                continue;
            }

            Assert.Contains(run.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.EndsWith(" come to Bree.", StringComparison.Ordinal));
            Assert.Equal(roll.Fired ? 1 : 0, Milestone.Texts(run).Count(t => t == joining));
            if (run.StateOf("frodo") == CharacterState.Active && run.StateOf("strider") == CharacterState.Active)
            {
                // Riders may fall upon them later that day, after the anchor took effect at Bree.
                Assert.Equal(roll.Fired, Assert.Single(run.Companies, c => c.Members.Contains("frodo")).Members.Contains("strider"));
            }

            Assert.Equal(roll.Fired ? "rivendell" : "bree", Assert.IsType<ReachPlaceGoal>(Assert.Single(run.GoalsOf("strider"))).Place);
        }

        var rolled = runs.Where(r => r.AnchorRolls.Any(a => a.Anchor == AnchorId)).ToList();
        Assert.True(rolled.Count > runs.Count / 2, $"The anchor rolled in only {rolled.Count} of {runs.Count} runs.");
        double rate = rolled.Count(r => r.AnchorRolls.Single(a => a.Anchor == AnchorId).Fired) / (double)rolled.Count;
        Assert.InRange(rate, anchor.Probability - 0.05, anchor.Probability + 0.05);
    }

    [Fact]
    public void WithStriderAsGuideTheCompanyLeavesTheRoadForTheMarshesAndWithoutHimTheHobbitsKeepToTheRoad()
    {
        const string marshes = "Frodo and his companions set out from Bree, making for Midgewater Marshes.";
        const string road = "Frodo and his companions set out from Bree, making for Weathertop.";
        int guided = 0;
        int unguided = 0;
        int seeds = 0;

        for (ulong seed = 1; seed <= 100; seed++)
        {
            var withStrider = Milestone.Play(seed, (AnchorId, true));
            var without = Milestone.Play(seed, (AnchorId, false));
            if (!withStrider.AnchorRolls.Any(r => r.Anchor == AnchorId) || !without.AnchorRolls.Any(r => r.Anchor == AnchorId))
            {
                continue;
            }

            seeds++;
            guided += Milestone.Texts(withStrider).Contains(marshes) ? 1 : 0;
            unguided += Milestone.Texts(without).Contains(road) ? 1 : 0;
        }

        Assert.True(seeds >= 50, $"Frodo reached Bree in only {seeds} of 100 seeds.");
        Assert.True(guided >= seeds * 0.8, $"Guided by Strider, the company took to the marshes in {guided} of {seeds} runs.");
        Assert.True(unguided >= seeds * 0.8, $"Without Strider, the hobbits kept to the Road in {unguided} of {seeds} runs.");
    }

    [Fact]
    public void OnTheRoadStriderJoinsTheHobbitsAtBreeBeforeTheyLeaveItAndLeadsThemIntoTheMarshes()
    {
        // Without word of the riders at Crickhollow, the hobbits take the Bridge and the Road, and come to Bree part way
        // through 29 September with time left to travel on. Strider's anchor takes effect while they are there, so he
        // joins them in Bree, and with him as guide they leave it for the Midgewater Marshes.
        const string marshes = "Frodo and his companions set out from Bree, making for Midgewater Marshes.";
        const string cameToBree = "Frodo and his companions come to Bree.";
        string joining = Assert.Single(Scenario.Anchors, a => a.Id == AnchorId).Template.Text.Replace("{date}: ", "", StringComparison.Ordinal);
        int seeds = 0;
        int guided = 0;

        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = Milestone.Play(seed, ("black-riders-in-the-shire", false), (AnchorId, true));
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            seeds++;
            var texts = Milestone.Texts(run);
            int came = texts.IndexOf(cameToBree);
            int joined = texts.IndexOf(joining);
            int left = texts.FindIndex(t => t.StartsWith("Frodo and his companions set out from Bree", StringComparison.Ordinal));
            Assert.True(came < joined && (left < 0 || joined < left), $"Seed {seed}: came to Bree at {came}, Strider joined at {joined}, left at {left}.");
            Assert.Equal(roll.Tick, run.Chronicle.Entries[joined].Tick);
            guided += texts.Contains(marshes) ? 1 : 0;
        }

        Assert.True(seeds >= 50, $"Frodo reached Bree in only {seeds} of 100 seeds.");
        Assert.True(guided >= seeds * 0.8, $"Guided by Strider, the company took to the marshes in {guided} of {seeds} runs.");
    }

    [Fact]
    public void TheAnchorNeverRollsWhenTheHobbitsNeverReachBree()
    {
        var stayInBuckland = Scenario with
        {
            Characters = [.. Scenario.Characters.Select(c => c.Id is "frodo" or "sam" or "merry" or "pippin" ? c with { Goals = [new ReachPlaceGoal("crickhollow", 1)] } : c)],
        };

        var runs = Enumerable.Range(1, 50).Select(seed => Run.Complete(stayInBuckland, (ulong)seed)).ToList();

        // Taken by the Black Riders, Frodo may yet get away from them at Bree. Otherwise he never comes there: time runs
        // out, or the riders take the Ring from him and the run ends there.
        var neverAtBree = runs.Where(r => !r.Chronicle.Entries.Any(e => e.Text.EndsWith("Frodo and his companions come to Bree.", StringComparison.Ordinal))).ToList();
        Assert.True(neverAtBree.Count > 40, $"Frodo came to Bree in {runs.Count - neverAtBree.Count} of {runs.Count} runs.");
        foreach (var run in neverAtBree)
        {
            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == AnchorId);
            Assert.DoesNotContain(run.Companies, c => c.Members.Contains("frodo") && c.Members.Contains("strider") && run.StateOf("strider") == CharacterState.Active);
        }
    }
}
