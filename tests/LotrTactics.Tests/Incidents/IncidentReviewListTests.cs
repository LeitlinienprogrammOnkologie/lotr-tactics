using System.Globalization;
using System.Text.RegularExpressions;
using LotrTactics.Core.Incidents;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.Incidents;

/// <summary>
/// The incidents are listed for the user's review in docs/incidents.md, as the anchors are in docs/m1-anchors.md and
/// docs/m2-anchors.md (spec "Content"). The list has to say what the files do: every incident of both maps, in the order
/// the scenario reads them, with its weight and the entry it writes.
/// </summary>
public partial class IncidentReviewListTests
{
    private static readonly string ReviewList = File.ReadAllText(RepoPaths.At("docs", "incidents.md")).ReplaceLineEndings("\n");

    private static IReadOnlyList<Incident> Incidents { get; } =
    [
        .. IncidentContentTests.Load("road-to-rivendell.json", "road-to-rivendell.json").Incidents.Incidents,
        .. IncidentContentTests.Load("helms-deep.json", "westfold.json").Incidents.Incidents,
    ];

    [Fact]
    public void TheReviewListNamesEveryIncidentInTheOrderTheScenariosReadThem()
    {
        var listed = ReviewList.Split('\n').Select(l => IncidentLine().Match(l)).Where(m => m.Success).Select(m => m.Groups["id"].Value);

        Assert.Equal(Incidents.Select(i => i.Id), listed);
    }

    [Fact]
    public void EachIncidentGivesItsNameWeightAndEntry()
    {
        Assert.All(Incidents, incident =>
        {
            string item = ItemOf(incident.Id);

            Assert.StartsWith($"- **{incident.Name}** (`{incident.Id}`)", item, StringComparison.Ordinal);
            Assert.Contains($"Weight {incident.Weight.ToString(CultureInfo.InvariantCulture)}.", item, StringComparison.Ordinal);
            Assert.Contains($"> {incident.Template.Text}", item, StringComparison.Ordinal);
        });
    }

    /// <summary>The list item for <paramref name="id"/>: its line and the lines indented under it.</summary>
    private static string ItemOf(string id)
    {
        var lines = ReviewList.Split('\n');
        int start = Array.FindIndex(lines, l => l.StartsWith("- **", StringComparison.Ordinal) && l.Contains($"(`{id}`)", StringComparison.Ordinal));
        Assert.True(start >= 0, $"docs/incidents.md has no item for '{id}'.");
        var item = lines.Skip(start + 1).TakeWhile(l => l.StartsWith("  ", StringComparison.Ordinal)).Select(l => l.Trim());
        return string.Join("\n", [lines[start], .. item]);
    }

    [GeneratedRegex(@"^- \*\*.+\*\* \(`(?<id>[^`]+)`\)")]
    private static partial Regex IncidentLine();
}
