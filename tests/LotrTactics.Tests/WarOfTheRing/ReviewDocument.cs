using System.Text.RegularExpressions;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// One of the War of the Ring's review documents in docs/war-of-the-ring/ (milestone 5, tickets 20 to 23), as the tests
/// that check the data against what the user accepted read it: the lines under a heading, the rows of a table, and the ids
/// in backticks in a cell. They read only headings and tables, so a rewrite of the prose touches nothing.
/// </summary>
internal sealed partial class ReviewDocument
{
    private readonly string[] _lines;

    /// <param name="name">The document's file name in docs/war-of-the-ring/, such as "cast.md".</param>
    public ReviewDocument(string name)
    {
        Path = RepoPaths.At("docs", "war-of-the-ring", name);
        _lines = File.ReadAllText(Path).ReplaceLineEndings("\n").Split('\n');
    }

    public string Path { get; }

    /// <summary>Every line of the document, in order.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>The lines from the heading <paramref name="heading"/>, such as "## Factions", up to the next heading of its level.</summary>
    public IEnumerable<string> Section(string heading) =>
        _lines.SkipWhile(l => l != heading).Skip(1).TakeWhile(l => !l.StartsWith("## ", StringComparison.Ordinal));

    /// <summary>The lines from the heading <paramref name="heading"/> up to the next heading of any level.</summary>
    public IEnumerable<string> Under(string heading) => Under(_lines, heading);

    /// <summary>
    /// The lines under the heading <paramref name="heading"/> in the section <paramref name="section"/>, up to the next
    /// heading of any level, as for a table of one arc's among several arcs' tables of the same name.
    /// </summary>
    public IEnumerable<string> Under(string section, string heading) => Under(Section(section), heading);

    /// <summary>
    /// The rows of the first table in <paramref name="lines"/>, after its header, each as <paramref name="row"/> reads it.
    /// It fails on a row it can't read, saying it's <paramref name="where"/>.
    /// </summary>
    public static IEnumerable<Match> Rows(IEnumerable<string> lines, string where, Regex row) =>
        lines
            .Where(l => l.StartsWith("| ", StringComparison.Ordinal) && !l.StartsWith("| ---", StringComparison.Ordinal))
            .Skip(1)
            .Select(l =>
            {
                var match = row.Match(l);
                Assert.True(match.Success, $"'{l}' is a row under {where} that can't be read.");
                return match;
            });

    /// <summary>The ids in backticks in <paramref name="cell"/>, such as "`elladan`, `elrohir`", in order: none for "none" or "".</summary>
    public static List<string> Ids(string cell) => [.. InBackticks().Matches(cell).Select(m => m.Groups["id"].Value)];

    /// <summary>
    /// A heading of the third level that names a faction or a region and gives its id, such as "### The Shire (`shire`)",
    /// with the groups "name" and "id".
    /// </summary>
    [GeneratedRegex(@"^### (?<name>.+) \(`(?<id>[a-z-]+)`\)$")]
    public static partial Regex HeadingWithId();

    /// <summary>An id in backticks, such as "`hobbiton`", with the group "id".</summary>
    [GeneratedRegex(@"`(?<id>[a-z0-9-]+)`")]
    public static partial Regex InBackticks();

    private static IEnumerable<string> Under(IEnumerable<string> lines, string heading) =>
        lines.SkipWhile(l => l != heading).Skip(1).TakeWhile(l => !l.StartsWith('#'));
}
