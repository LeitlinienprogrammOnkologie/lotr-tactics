using LotrTactics.Core.Anchors;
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
    public void InEveryRunTheAnchorRollsOnTheDayTheHobbitsReachBreeAndStriderJoinsThemOnlyWhereItFires()
    {
        var anchor = Assert.Single(Scenario.Anchors, a => a.Id == AnchorId);
        string joining = anchor.Template.Text.Replace("{date}: ", "", StringComparison.Ordinal);

        var runs = Enumerable.Range(1, 1000).Select(seed => Run.Complete(Scenario, (ulong)seed)).ToList();

        foreach (var run in runs)
        {
            var roll = Assert.Single(run.AnchorRolls, r => r.Anchor == AnchorId);
            Assert.Equal("27 September 3018", Scenario.Calendar.Format(run.Date));
            Assert.Equal(run.Tick, roll.Tick);

            var hobbits = Assert.Single(run.Companies, c => c.Members.Contains("frodo"));
            Assert.Equal(roll.Fired, hobbits.Members.Contains("strider"));
            Assert.Equal(roll.Fired ? 1 : 0, run.Chronicle.Entries.Count(e => e.Text.EndsWith(joining, StringComparison.Ordinal)));
        }

        double rate = runs.Count(r => r.AnchorRolls.Single().Fired) / (double)runs.Count;
        Assert.InRange(rate, anchor.Probability - 0.05, anchor.Probability + 0.05);
        Assert.Contains(runs, r => !r.AnchorRolls.Single().Fired);
    }

    [Fact]
    public void TheAnchorNeverRollsWhenTheHobbitsNeverReachBree()
    {
        var stayInBuckland = Scenario with
        {
            Characters = [.. Scenario.Characters.Select(c => c.Id == "frodo" ? c with { Goals = [new ReachPlaceGoal("crickhollow", 1)] } : c)],
        };

        foreach (ulong seed in Enumerable.Range(1, 50).Select(s => (ulong)s))
        {
            var run = Run.Complete(stayInBuckland, seed);

            Assert.Equal("out-of-time", run.EndedBy);
            Assert.Empty(run.AnchorRolls);
            var strider = Assert.Single(run.Companies, c => c.Members.Contains("strider"));
            Assert.Equal((1, new AtPlace("bree")), (strider.Members.Count, strider.Position));
        }
    }
}
