using System.Globalization;
using System.Text.RegularExpressions;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The War of the Ring's anchors as the user reviewed them in docs/war-of-the-ring/anchors.md (milestone 5, ticket 23),
/// read from its tables: each arc's "At a glance", with an anchor's name, chance, hinge, what it follows and source, and
/// its "What each needs and does". The scenario's anchors are checked against it, so the data and the review name the same
/// anchors with the same values.
/// </summary>
internal static partial class AnchorsList
{
    public static string Path { get; } = RepoPaths.At("docs", "war-of-the-ring", "anchors.md");

    /// <summary>
    /// The bearers of the ten anchors alike in "The Ring taken", in their order: the row for the first stands for all ten,
    /// each with its bearer's id at the end of its own (anchors, "Arc: The Ring taken").
    /// </summary>
    public static IReadOnlyList<string> BearersToBaradDur { get; } =
        ["witch-king", .. Enumerable.Range(1, 8).Select(n => $"black-rider-{n}"), "frodo"];

    private const string TenAlike = "the-ring-comes-to-barad-dur-";

    private static readonly string[] Lines = File.ReadAllText(Path).ReplaceLineEndings("\n").Split('\n');

    /// <summary>
    /// The anchors, by arc in the document's order and in each arc in the order of its tables, the ten alike written out.
    /// </summary>
    public static IReadOnlyList<ListedAnchor> Anchors { get; } = ReadAnchors();

    /// <summary>
    /// The Ring's values as the review proposed them, in "The Ring"'s table: the "Proposed" cell of each row, by what it
    /// is, such as "Drain" or "Bound".
    /// </summary>
    public static IReadOnlyDictionary<string, string> Ring { get; } =
        Lines.SkipWhile(l => l != "## The Ring").Skip(1).TakeWhile(l => !l.StartsWith("## ", StringComparison.Ordinal))
            .Where(l => l.StartsWith("| ", StringComparison.Ordinal) && !l.StartsWith("| ---", StringComparison.Ordinal))
            .Skip(1)
            .Select(l =>
            {
                var match = RingRow().Match(l);
                Assert.True(match.Success, $"'{l}' is a row of the Ring's table that can't be read.");
                return match;
            })
            .ToDictionary(m => m.Groups["what"].Value, m => m.Groups["proposed"].Value);

    /// <summary>The ids in backticks in <paramref name="text"/>, in order.</summary>
    public static IReadOnlyList<string> IdsIn(string text) => [.. InBackticks().Matches(text).Select(m => m.Groups["id"].Value)];

    /// <summary>
    /// The numbers in <paramref name="text"/> outside backticks, such as the 30 and the 45 of "`theoden` will +30, hope +45",
    /// without their signs.
    /// </summary>
    public static IReadOnlyList<decimal> NumbersIn(string text) =>
        [.. Number().Matches(InBackticks().Replace(text, "")).Select(m => decimal.Parse(m.Value, CultureInfo.InvariantCulture))];

    private static List<ListedAnchor> ReadAnchors()
    {
        var anchors = new List<ListedAnchor>();
        foreach (string arc in Lines.Select(l => ArcHeading().Match(l)).Where(m => m.Success).Select(m => m.Groups["arc"].Value))
        {
            var glance = Rows($"## Arc: {arc}", "### At a glance", GlanceRow()).ToList();
            var needs = Rows($"## Arc: {arc}", "### What each needs and does", NeedsRow()).ToDictionary(m => m.Groups["id"].Value);
            Assert.Equal(glance.Select(m => m.Groups["id"].Value), needs.Keys);
            foreach (var row in glance)
            {
                string id = row.Groups["id"].Value;
                var what = needs[id];
                foreach (string bearer in id.StartsWith(TenAlike, StringComparison.Ordinal) ? BearersToBaradDur : [""])
                {
                    anchors.Add(new ListedAnchor(
                        arc,
                        bearer is "" ? id : TenAlike + bearer,
                        row.Groups["name"].Value,
                        decimal.Parse(row.Groups["proposed"].Value, CultureInfo.InvariantCulture) / 100,
                        row.Groups["hinge"].Success,
                        row.Groups["follows"].Success ? row.Groups["follows"].Value : null,
                        SourceOf(row.Groups["source"].Value),
                        Bearing(what.Groups["needs"].Value, bearer),
                        Bearing(what.Groups["does"].Value, bearer),
                        bearer is "" ? null : bearer));
                }
            }
        }

        return anchors;
    }

    /// <summary>
    /// The source as the anchor's data has it: the document's, without the "New" that marks an event no slice had, which
    /// says something of the document and not of the source (anchors, "How to read the sources").
    /// </summary>
    private static string SourceOf(string cell) =>
        cell.EndsWith(". New", StringComparison.Ordinal) ? cell[..^". New".Length] : cell;

    /// <summary>A cell of the row for the ten alike, with the first bearer's id put right for <paramref name="bearer"/>.</summary>
    private static string Bearing(string cell, string bearer) =>
        bearer is "" ? cell : cell.Replace("`witch-king`", $"`{bearer}`", StringComparison.Ordinal);

    /// <summary>
    /// The rows of the table under the heading <paramref name="table"/> in the section <paramref name="section"/>, which
    /// <paramref name="row"/> reads. It fails on a row it can't read.
    /// </summary>
    private static IEnumerable<Match> Rows(string section, string table, Regex row) =>
        Lines.SkipWhile(l => l != section).Skip(1).TakeWhile(l => !l.StartsWith("## ", StringComparison.Ordinal))
            .SkipWhile(l => l != table).Skip(1).TakeWhile(l => !l.StartsWith('#'))
            .Where(l => l.StartsWith("| ", StringComparison.Ordinal) && !l.StartsWith("| ---", StringComparison.Ordinal))
            .Skip(1)
            .Select(l =>
            {
                var match = row.Match(l);
                Assert.True(match.Success, $"'{l}' is a row under '{section}', '{table}' that can't be read.");
                return match;
            });

    [GeneratedRegex(@"^\| (?<what>[^|]+?) \| (?<proposed>[^|]+?) \| [^|]+ \|$")]
    private static partial Regex RingRow();

    [GeneratedRegex(@"`(?<id>[a-z0-9-]+)`")]
    private static partial Regex InBackticks();

    [GeneratedRegex(@"[0-9]+(?:\.[0-9]+)?")]
    private static partial Regex Number();

    [GeneratedRegex(@"^## Arc: (?<arc>.+)$")]
    private static partial Regex ArcHeading();

    [GeneratedRegex(@"^\| `(?<id>[a-z0-9-]+)` \| (?<name>[^|]+?) \| (?:[0-9]+%)? ?\| (?<proposed>[0-9]+)% \| (?<hinge>yes)? ?\| (?:`(?<follows>[a-z0-9-]+)`)? ?\| (?<source>[^|]+?) \|$")]
    private static partial Regex GlanceRow();

    [GeneratedRegex(@"^\| `(?<id>[a-z0-9-]+)` \| (?<needs>[^|]+?) \| (?<does>[^|]+?) \|(?: [^|]* \|)?$")]
    private static partial Regex NeedsRow();
}

/// <summary>
/// An anchor in the reviewed list: its arc, id, name, chance as proposed, whether it is a hinge, what it follows, its
/// source, and what it needs and does in the document's words, and for one of the ten alike, its bearer.
/// </summary>
internal sealed record ListedAnchor(
    string Arc, string Id, string Name, decimal Probability, bool Hinge, string? Follows, string Source, string Needs, string Does, string? Bearer);
