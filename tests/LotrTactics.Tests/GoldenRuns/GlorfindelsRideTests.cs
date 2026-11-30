using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// Glorfindel's ride: sent out from Rivendell along the Road, the Elf-lord meets Frodo at the Last Bridge, no earlier than
/// 11 October, and rides on with the company. Without the anchor, he stays in Rivendell.
/// </summary>
public class GlorfindelsRideTests
{
    private const string AnchorId = "glorfindels-ride";

    [Fact]
    public void TheAnchorRollsWhenFrodoComesToTheLastBridgeFrom11OctoberAndGlorfindelJoinsHimThereWhereItFires()
    {
        var from = Milestone.Scenario.Calendar.Parse("11 October 3018");
        int fired = 0;
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var run = Milestone.PlayUntilRolled(AnchorId, seed);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            var day = run.Chronicle.Entries.Where(e => e.Tick == roll.Tick).ToList();
            Assert.Contains(day, e => e.Text.EndsWith(" come to Last Bridge.", StringComparison.Ordinal));
            Assert.True(Milestone.Scenario.Calendar.Parse(day[0].Date) >= from);
            var company = Assert.Single(run.Companies, c => c.Members.Contains("frodo"));
            Assert.Equal(roll.Fired, company.Members.Contains("glorfindel"));
            fired += roll.Fired ? 1 : 0;
        }

        Assert.InRange(fired, 30, 100);
    }

    [Fact]
    public void WithoutTheAnchorGlorfindelStaysInRivendell()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Milestone.Play(seed, (AnchorId, false));

            var glorfindel = Assert.Single(run.Companies, c => c.Members.Contains("glorfindel"));
            Assert.Equal(["glorfindel"], glorfindel.Members);
            Assert.Equal(new AtPlace("rivendell"), glorfindel.Position);
        }
    }
}
