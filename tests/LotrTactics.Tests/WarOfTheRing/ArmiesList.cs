using System.Globalization;
using System.Text.RegularExpressions;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The War of the Ring's armies and owned places as the user reviewed them in docs/war-of-the-ring/armies.md (milestone 5,
/// ticket 22), read from its tables: the armies under the heading of their faction, the fortified places, the open places
/// by owner, and the places no one owns by region. The scenario's armies and places are checked against it, so the data and
/// the review name the same armies with the same values.
/// </summary>
internal static partial class ArmiesList
{
    public static string Path { get; } = RepoPaths.At("docs", "war-of-the-ring", "armies.md");

    private static readonly string[] Lines = File.ReadAllText(Path).ReplaceLineEndings("\n").Split('\n');

    /// <summary>The armies, in the order of the tables, each with the faction whose heading they are under.</summary>
    public static IReadOnlyList<ListedArmy> Armies { get; } = ReadArmies();

    /// <summary>The fortified places, in the order of their table, each with its owner and fortifications.</summary>
    public static IReadOnlyList<ListedPlace> Fortified { get; } =
        Rows("### Fortified places", FortifiedRow())
            .Select(m => new ListedPlace(m.Groups["place"].Value, m.Groups["owner"].Value, int.Parse(m.Groups["fortifications"].Value, CultureInfo.InvariantCulture)))
            .ToList();

    /// <summary>The open places, by owner in the order of their table, each owner's in the order its row names them.</summary>
    public static IReadOnlyList<ListedPlace> Open { get; } =
        Rows("### Open places", ListRow())
            .SelectMany(m => Ids(m.Groups["places"].Value).Select(place => new ListedPlace(place, Id(m.Groups["first"].Value), 0)))
            .ToList();

    /// <summary>The places no one owns, by region in the order of their table.</summary>
    public static IReadOnlyList<string> Unowned { get; } =
        [.. Rows("### Places no one owns", ListRow()).SelectMany(m => Ids(m.Groups["places"].Value))];

    private static List<ListedArmy> ReadArmies()
    {
        var armies = new List<ListedArmy>();
        string? faction = null;
        foreach (string line in Section("## The armies"))
        {
            var heading = FactionHeading().Match(line);
            if (heading.Success)
            {
                faction = heading.Groups["id"].Value;
                continue;
            }

            var row = ArmyRow().Match(line);
            if (!row.Success)
            {
                Assert.False(line.StartsWith("| `", StringComparison.Ordinal), $"'{line}' is a row of the armies that can't be read.");
                continue;
            }

            Assert.NotNull(faction);
            armies.Add(new ListedArmy(
                row.Groups["id"].Value,
                row.Groups["name"].Value,
                faction,
                int.Parse(row.Groups["strength"].Value, NumberStyles.AllowThousands, CultureInfo.InvariantCulture),
                int.Parse(row.Groups["morale"].Value, CultureInfo.InvariantCulture),
                decimal.Parse(row.Groups["pace"].Value, CultureInfo.InvariantCulture),
                row.Groups["home"].Value,
                row.Groups["leader"].Value is "none" ? null : Id(row.Groups["leader"].Value)));
        }

        return armies;
    }

    /// <summary>The lines from the heading <paramref name="heading"/> up to the next heading of its level.</summary>
    private static IEnumerable<string> Section(string heading) =>
        Lines.SkipWhile(l => l != heading).Skip(1).TakeWhile(l => !l.StartsWith("## ", StringComparison.Ordinal));

    /// <summary>
    /// The rows of the table under the heading <paramref name="heading"/>, up to the next heading, that
    /// <paramref name="row"/> reads. It fails on a row it can't read.
    /// </summary>
    private static IEnumerable<Match> Rows(string heading, Regex row) =>
        Lines.SkipWhile(l => l != heading).Skip(1).TakeWhile(l => !l.StartsWith('#'))
            .Where(l => l.StartsWith("| ", StringComparison.Ordinal) && !l.StartsWith("| ---", StringComparison.Ordinal))
            .Skip(1)
            .Select(l =>
            {
                var match = row.Match(l);
                Assert.True(match.Success, $"'{l}' is a row under '{heading}' that can't be read.");
                return match;
            });

    /// <summary>The ids in backticks in <paramref name="cell"/>, such as "`hobbiton`, `bywater`", in order.</summary>
    private static List<string> Ids(string cell) => [.. InBackticks().Matches(cell).Select(m => m.Groups["id"].Value)];

    /// <summary>The one id in backticks that <paramref name="cell"/> is.</summary>
    private static string Id(string cell) => Assert.Single(Ids(cell));

    [GeneratedRegex(@"^### (?<name>.+) \(`(?<id>[a-z-]+)`\)$")]
    private static partial Regex FactionHeading();

    [GeneratedRegex(@"`(?<id>[a-z0-9-]+)`")]
    private static partial Regex InBackticks();

    [GeneratedRegex(@"^\| `(?<id>[a-z-]+)` \| (?<name>[^|]+?) \| (?<strength>[0-9,]+) \| (?:canon|part canon|slice|estimate) \| (?<morale>[0-9]+) \| (?<pace>[0-9.]+) \| `(?<home>[a-z-]+)` \| (?<leader>none|`[a-z0-9-]+`) \| [^|]+ \|$")]
    private static partial Regex ArmyRow();

    [GeneratedRegex(@"^\| `(?<place>[a-z-]+)` \| `(?<owner>[a-z-]+)` \| (?<fortifications>[0-9]+) \| [^|]+ \|$")]
    private static partial Regex FortifiedRow();

    [GeneratedRegex(@"^\| (?<first>[^|]+?) \| (?<places>`[a-z-]+`(?:, `[a-z-]+`)*) \|$")]
    private static partial Regex ListRow();
}

/// <summary>
/// An army in the reviewed list: its id and name, the faction whose heading it is under, its strength, morale and march
/// pace, the home it starts at and holds, and its leader, if it has one.
/// </summary>
internal sealed record ListedArmy(
    string Id, string Name, string Faction, int Strength, int Morale, decimal Pace, string Home, string? Leader);

/// <summary>A place in the reviewed list with its owner and fortifications, 0 for an open place.</summary>
internal sealed record ListedPlace(string Place, string Owner, int Fortifications);
