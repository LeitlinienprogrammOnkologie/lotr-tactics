using LotrTactics.Core.Anchors;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The first anchor of the milestone-1 scenario: Strider waits at Bree and joins the hobbits' company when they get
/// there. Everything about him is scenario data (ADR-0005); <c>EngineContentTests</c> keeps his name out of the core.
/// </summary>
public class StriderAtBreeTests
{
    private const string AnchorId = "strider-joins-at-bree";

    private static readonly Scenario Scenario = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    [Fact]
    public void StriderWaitsAloneAtBreeAndJoinsFrodosCompanyWhenFrodoAndHeAreBothThere()
    {
        var strider = Assert.Single(Scenario.Companies, c => c.Members.Contains("strider"));
        Assert.Equal(["strider"], strider.Members);
        Assert.Equal(new AtPlace("bree"), strider.Position);

        var anchor = Assert.Single(Scenario.Anchors, a => a.Id == AnchorId);
        var at = Assert.IsType<CharactersAtPlace>(Assert.Single(anchor.Preconditions));
        Assert.Equal(["frodo", "strider"], at.Characters);
        Assert.Equal("bree", at.Place);
        Assert.Equal([new JoinCompany("strider", CompanyOf: "frodo")], anchor.Effects);
        Assert.InRange(anchor.Probability, 0.5, 1);
    }

    [Fact]
    public void TheAnchorRollsOnTheDayFrodoReachesBreeWhileStriderIsThereAndStriderJoinsHimOnlyWhereItFires()
    {
        var anchor = Assert.Single(Scenario.Anchors, a => a.Id == AnchorId);
        string joining = anchor.Template.Text.Replace("{date}: ", "", StringComparison.Ordinal);

        var runs = Enumerable.Range(1, 1000).Select(seed => Run.Complete(Scenario, (ulong)seed)).ToList();

        foreach (var run in runs)
        {
            var strider = run.Companies.SingleOrDefault(c => c.Members.Contains("strider"));
            bool striderWaits = run.StateOf("strider") == CharacterState.Active && strider?.Position == new AtPlace("bree");
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                // Frodo never came to Bree, killed or taken on the way, or Strider was no longer there to meet him.
                Assert.True(run.EndedBy != "frodo-reaches-bree" || !striderWaits);
                Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.EndsWith(joining, StringComparison.Ordinal));
                continue;
            }

            Assert.Equal(("frodo-reaches-bree", run.Tick), (run.EndedBy, roll.Tick));
            var hobbits = Assert.Single(run.Companies, c => c.Members.Contains("frodo"));
            Assert.Equal(roll.Fired, hobbits.Members.Contains("strider"));
            Assert.Equal(roll.Fired ? 1 : 0, run.Chronicle.Entries.Count(e => e.Text.EndsWith(joining, StringComparison.Ordinal)));
        }

        var rolled = runs.Where(r => r.AnchorRolls.Count > 0).ToList();
        Assert.True(rolled.Count > runs.Count / 2, $"The anchor rolled in only {rolled.Count} of {runs.Count} runs.");
        double rate = rolled.Count(r => r.AnchorRolls.Single().Fired) / (double)rolled.Count;
        Assert.InRange(rate, anchor.Probability - 0.05, anchor.Probability + 0.05);
        Assert.Contains(rolled, r => !r.AnchorRolls.Single().Fired);
    }

    [Fact]
    public void TheAnchorNeverRollsWhenTheHobbitsNeverReachBree()
    {
        var stayInBuckland = Scenario with
        {
            Characters = [.. Scenario.Characters.Select(c => c.Id == "frodo" ? c with { Goals = [new ReachPlaceGoal("crickhollow", 1)] } : c)],
        };

        var runs = Enumerable.Range(1, 50).Select(seed => Run.Complete(stayInBuckland, (ulong)seed)).ToList();

        // Taken by the Black Riders, Frodo may yet get away from them at Bree. Otherwise he never comes there: time runs
        // out, or the riders take the Ring from him and the run ends there.
        var neverAtBree = runs.Where(r => r.EndedBy != "frodo-reaches-bree").ToList();
        Assert.True(neverAtBree.Count > 40, $"Frodo came to Bree in {runs.Count - neverAtBree.Count} of {runs.Count} runs.");
        foreach (var run in neverAtBree)
        {
            Assert.Empty(run.AnchorRolls);
            Assert.DoesNotContain(run.Companies, c => c.Members.Contains("frodo") && c.Members.Contains("strider") && run.StateOf("strider") == CharacterState.Active);
        }
    }
}
