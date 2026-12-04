using System.Globalization;
using System.Text.RegularExpressions;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The War of the Ring's cast as the user reviewed it in docs/war-of-the-ring/cast.md (milestone 5, ticket 21), read from
/// its tables: the factions, the characters under the heading of their faction or "In no faction", and the companies of two
/// or more. The scenario's factions and characters are checked against it, so the data and the review name the same people.
/// </summary>
internal static partial class CastList
{
    public static string Path { get; } = RepoPaths.At("docs", "war-of-the-ring", "cast.md");

    private static readonly string[] Lines = File.ReadAllText(Path).ReplaceLineEndings("\n").Split('\n');

    /// <summary>The factions, in the order of their table.</summary>
    public static IReadOnlyList<ListedFaction> Factions { get; } =
        Section("## Factions").Select(l => FactionRow().Match(l)).Where(m => m.Success).Select(m =>
        {
            string disposition = m.Groups["disposition"].Value;
            return new ListedFaction(
                m.Groups["id"].Value,
                m.Groups["name"].Value,
                Number(disposition.Split(',')[0]),
                disposition.EndsWith(", fixed", StringComparison.Ordinal),
                Ids(m.Groups["leader"].Value).SingleOrDefault(),
                Ids(m.Groups["succession"].Value),
                m.Groups["resistance"].Value is { Length: > 0 } resistance ? int.Parse(resistance, CultureInfo.InvariantCulture) : null,
                Ids(m.Groups["cares"].Value));
        }).ToList();

    /// <summary>The characters, in the order of the tables, each with the faction whose heading they are under, or none.</summary>
    public static IReadOnlyList<ListedCharacter> Characters { get; } = ReadCharacters();

    /// <summary>The companies of two or more, in the order of their table.</summary>
    public static IReadOnlyList<ListedCompany> Companies { get; } =
        Section("## Companies of two or more").Select(l => CompanyRow().Match(l)).Where(m => m.Success)
            .Select(m => new ListedCompany(m.Groups["id"].Value, m.Groups["name"].Value, Ids(m.Groups["members"].Value), m.Groups["at"].Value))
            .ToList();

    private static List<ListedCharacter> ReadCharacters()
    {
        var characters = new List<ListedCharacter>();
        string? faction = null;
        foreach (string line in Section("## Characters"))
        {
            var heading = FactionHeading().Match(line);
            if (heading.Success)
            {
                faction = heading.Groups["id"].Value;
                continue;
            }

            if (line == "### In no faction")
            {
                faction = null;
                continue;
            }

            var row = (faction is null ? FactionlessRow() : CharacterRow()).Match(line);
            if (!row.Success)
            {
                Assert.False(line.StartsWith("| `", StringComparison.Ordinal), $"'{line}' is a row of the cast that can't be read.");
                continue;
            }

            int[] ratings = [.. row.Groups["ratings"].Value.Split('/').Select(r => int.Parse(r, CultureInfo.InvariantCulture))];
            int[] pools = [.. row.Groups["pools"].Value.Split('/').Select(p => int.Parse(p, CultureInfo.InvariantCulture))];
            characters.Add(new ListedCharacter(
                row.Groups["id"].Value,
                row.Groups["name"].Value,
                faction,
                faction is null ? Number(row.Groups["disposition"].Value.Split(',')[0]) : null,
                ratings,
                pools[0],
                pools[1],
                row.Groups["verb"].Value,
                row.Groups["goal"].Value,
                row.Groups["at"].Value,
                row.Groups["company"].Success ? row.Groups["company"].Value : null));
        }

        return characters;
    }

    /// <summary>The lines from the heading <paramref name="heading"/> up to the next heading of its level.</summary>
    private static IEnumerable<string> Section(string heading) =>
        Lines.SkipWhile(l => l != heading).Skip(1).TakeWhile(l => !l.StartsWith("## ", StringComparison.Ordinal));

    /// <summary>A whole number as the document writes it, with a true minus sign for one below 0.</summary>
    private static int Number(string text) => int.Parse(text.Replace('−', '-'), CultureInfo.InvariantCulture);

    /// <summary>The ids in backticks in <paramref name="cell"/>, such as "`elladan`, `elrohir`", in order: none for "none" or "".</summary>
    private static List<string> Ids(string cell) => [.. InBackticks().Matches(cell).Select(m => m.Groups["id"].Value)];

    [GeneratedRegex(@"^### (?<name>.+) \(`(?<id>[a-z-]+)`\)$")]
    private static partial Regex FactionHeading();

    [GeneratedRegex(@"`(?<id>[a-z0-9-]+)`")]
    private static partial Regex InBackticks();

    [GeneratedRegex(@"^\| `(?<id>[a-z-]+)` \| (?<name>[^|]+?) \| (?<disposition>[−0-9]+(?:, (?:fixed|neutral))?) \| (?<leader>[^|]+?) \| (?<succession>[^|]+?) \| (?<resistance>[0-9]*) ?\| (?<cares>[^|]*?) ?\| [^|]+ \|$")]
    private static partial Regex FactionRow();

    [GeneratedRegex(@"^\| `(?<id>[a-z0-9-]+)` \| (?<name>[^|]+?) \| (?<ratings>[0-9]+(?:/[0-9]+){4}) \| (?<pools>[0-9]+/[0-9]+) \| (?<verb>reach|hold) `(?<goal>[a-z-]+)` \| `(?<at>[a-z-]+)`(?:, in `(?<company>[a-z-]+)`)? \| [^|]+ \|$")]
    private static partial Regex CharacterRow();

    [GeneratedRegex(@"^\| `(?<id>[a-z0-9-]+)` \| (?<name>[^|]+?) \| (?<disposition>[−0-9]+(?:, neutral)?) \| (?<ratings>[0-9]+(?:/[0-9]+){4}) \| (?<pools>[0-9]+/[0-9]+) \| (?<verb>reach|hold) `(?<goal>[a-z-]+)` \| `(?<at>[a-z-]+)` \| [^|]+ \|$")]
    private static partial Regex FactionlessRow();

    [GeneratedRegex(@"^\| `(?<id>[a-z-]+)` \| (?<name>[^|]+?) \| (?<members>`[^|]+`) \| `(?<at>[a-z-]+)` \|$")]
    private static partial Regex CompanyRow();
}

/// <summary>
/// A faction in the reviewed cast: its id and name, its disposition toward the Free Peoples' side (below 0 toward the
/// Shadow's), whether it is fixed, its leader, line of succession and resistance, if it has them, and the places it cares about.
/// </summary>
internal sealed record ListedFaction(
    string Id, string Name, int Disposition, bool Fixed, string? Leader, IReadOnlyList<string> Succession, int? Resistance, IReadOnlyList<string> Cares);

/// <summary>
/// A character in the reviewed cast: their id, name and faction, or none and a disposition of their own, their ratings as
/// prowess, stealth, perception, leadership and persuasion, their will and hope, their one goal ("reach" or "hold" and a
/// place), where they start, and the company of two or more they start in, if any.
/// </summary>
internal sealed record ListedCharacter(
    string Id,
    string Name,
    string? Faction,
    int? Disposition,
    IReadOnlyList<int> Ratings,
    int Will,
    int Hope,
    string Verb,
    string Goal,
    string At,
    string? Company);

/// <summary>A company of two or more in the reviewed cast: its id, name, members and where it starts.</summary>
internal sealed record ListedCompany(string Id, string Name, IReadOnlyList<string> Members, string At);
