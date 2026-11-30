using System.Globalization;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone's anchors are where the game's feel lives, so they are listed for the user's review in
/// docs/m1-anchors.md (design §13). The list has to say what the scenario does: every anchor, in the scenario's order,
/// with its starting probability, and every anchor it depends on.
/// </summary>
public class AnchorReviewListTests
{
    private static readonly string ReviewList = File.ReadAllText(RepoPaths.At("docs", "m1-anchors.md")).ReplaceLineEndings("\n");

    [Fact]
    public void TheReviewListHasASectionForEveryAnchorInTheScenariosOrder()
    {
        var headings = ReviewList.Split('\n').Where(l => l.StartsWith("## ", StringComparison.Ordinal)).ToList();

        Assert.Equal(
            Milestone.Scenario.Anchors.Select((a, i) => $"## {i + 1}. {a.Name} (`{a.Id}`)"),
            headings.Where(h => h.Contains('`', StringComparison.Ordinal)));
    }

    [Fact]
    public void EachSectionGivesTheAnchorsStartingProbabilityAndTheAnchorsItDependsOn()
    {
        foreach (var anchor in Milestone.Scenario.Anchors)
        {
            string section = SectionOf(anchor.Id);

            string percent = (anchor.Probability * 100).ToString("0.#", CultureInfo.InvariantCulture);
            Assert.Contains($"**Starting probability:** {percent}%", section, StringComparison.Ordinal);
            foreach (string other in anchor.Preconditions.OfType<Core.Anchors.AnchorFired>().Select(f => f.Anchor)
                .Concat(anchor.Preconditions.OfType<Core.Anchors.AnchorNotFired>().Select(f => f.Anchor)))
            {
                Assert.Contains($"`{other}`", section, StringComparison.Ordinal);
            }
        }
    }

    private static string SectionOf(string anchor)
    {
        int start = ReviewList.IndexOf($"(`{anchor}`)\n", StringComparison.Ordinal);
        Assert.True(start >= 0, $"docs/m1-anchors.md has no section for '{anchor}'.");
        int end = ReviewList.IndexOf("\n## ", start, StringComparison.Ordinal);
        return end < 0 ? ReviewList[start..] : ReviewList[start..end];
    }
}
