using System.Globalization;
using LotrTactics.Core.Anchors;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The anchors of the milestone-3 scenario are listed for the user's review in docs/m3-anchors.md (design §13), as
/// milestones 1 and 2's are. The list has to say what the scenario does: every anchor, in the scenario's order, with its
/// preconditions, its starting probability, every anchor it depends on, and its canonical basis, or that it has none.
/// </summary>
public class RohanAndTheEntsAnchorReviewListTests
{
    private static readonly string ReviewList = File.ReadAllText(RepoPaths.At("docs", "m3-anchors.md")).ReplaceLineEndings("\n");

    [Fact]
    public void TheReviewListHasASectionForEveryAnchorInTheScenariosOrder()
    {
        var headings = ReviewList.Split('\n').Where(l => l.StartsWith("## ", StringComparison.Ordinal)).ToList();

        Assert.Equal(
            RohanAndTheEnts.Scenario.Anchors.Select((a, i) => $"## {i + 1}. {a.Name} (`{a.Id}`)"),
            headings.Where(h => h.Contains('`', StringComparison.Ordinal)));
    }

    [Fact]
    public void EachSectionGivesThePreconditionsTheStartingProbabilityTheAnchorsItDependsOnAndItsCanonicalBasis()
    {
        foreach (var anchor in RohanAndTheEnts.Scenario.Anchors)
        {
            string section = SectionOf(anchor.Id);

            Assert.Contains("**Preconditions:**", section, StringComparison.Ordinal);
            string percent = (anchor.Probability * 100).ToString("0.#", CultureInfo.InvariantCulture);
            Assert.Contains($"**Starting probability:** {percent}%", section, StringComparison.Ordinal);
            foreach (string other in anchor.Preconditions.OfType<AnchorFired>().Select(f => f.Anchor)
                .Concat(anchor.Preconditions.OfType<AnchorNotFired>().Select(f => f.Anchor)))
            {
                Assert.Contains($"`{other}`", section, StringComparison.Ordinal);
            }

            // Design §3: an event with no canonical basis starts near zero, for Fate to raise.
            Assert.Contains(
                anchor.Probability <= 0.05 ? "**Canonical basis:** none" : "**Canonical basis:** ",
                section,
                StringComparison.Ordinal);
        }
    }

    private static string SectionOf(string anchor)
    {
        int start = ReviewList.IndexOf($"(`{anchor}`)\n", StringComparison.Ordinal);
        Assert.True(start >= 0, $"docs/m3-anchors.md has no section for '{anchor}'.");
        int end = ReviewList.IndexOf("\n## ", start, StringComparison.Ordinal);
        return end < 0 ? ReviewList[start..] : ReviewList[start..end];
    }
}
