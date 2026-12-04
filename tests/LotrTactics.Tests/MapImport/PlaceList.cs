using System.Text.RegularExpressions;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// The War of the Ring's places as the user reviewed them in docs/war-of-the-ring/places.md (milestone 5, ticket 20),
/// read from its tables: the regions and their places, the routes, and the dated journeys, both those that calibrate
/// travel days and those left uncalibrated. The map and its import recipe are checked against it.
/// </summary>
internal static partial class PlaceList
{
    public static string Path { get; } = RepoPaths.At("docs", "war-of-the-ring", "places.md");

    private static readonly string[] Lines = File.ReadAllText(Path).ReplaceLineEndings("\n").Split('\n');

    /// <summary>The regions, in the order of their headings.</summary>
    public static IReadOnlyList<(string Id, string Name)> Regions { get; } =
        Section("## The places").Select(l => RegionHeading().Match(l)).Where(m => m.Success)
            .Select(m => (m.Groups["id"].Value, m.Groups["name"].Value)).ToList();

    /// <summary>The places, in the order of the tables, each with the region whose heading it is under.</summary>
    public static IReadOnlyList<ListedPlace> Places { get; } = ReadPlaces();

    /// <summary>The routes, in the order of the tables.</summary>
    public static IReadOnlyList<ListedRoute> Routes { get; } =
        Section("## The routes").Select(l => RouteRow().Match(l)).Where(m => m.Success)
            .Select(m => new ListedRoute(
                m.Groups["from"].Value, m.Groups["to"].Value, m.Groups["way"].Value, m.Groups["terrain"].Value,
                int.Parse(m.Groups["danger"].Value, System.Globalization.CultureInfo.InvariantCulture)))
            .ToList();

    /// <summary>The dated journeys that calibrate travel days, in the order the import takes them.</summary>
    public static IReadOnlyList<IReadOnlyList<(string Place, string? Date)>> Journeys { get; } =
        Section("## The dated journeys").TakeWhile(l => !l.StartsWith("### ", StringComparison.Ordinal))
            .Select(l => JourneyRow().Match(l)).Where(m => m.Success)
            .Select(m => Stops(m.Groups["stops"].Value)).ToList();

    /// <summary>The dated journeys left uncalibrated, with who made them and the reason.</summary>
    public static IReadOnlyList<(string Who, IReadOnlyList<(string Place, string? Date)> Stops, string Reason)> Uncalibrated { get; } =
        Section("## The dated journeys").SkipWhile(l => !l.StartsWith("### Left uncalibrated", StringComparison.Ordinal))
            .Select(l => UncalibratedRow().Match(l)).Where(m => m.Success)
            .Select(m => (m.Groups["who"].Value, (IReadOnlyList<(string Place, string? Date)>)Stops(m.Groups["stops"].Value), m.Groups["reason"].Value))
            .ToList();

    private static List<ListedPlace> ReadPlaces()
    {
        var places = new List<ListedPlace>();
        string? region = null;
        foreach (string line in Section("## The places"))
        {
            var heading = RegionHeading().Match(line);
            if (heading.Success)
            {
                region = heading.Groups["id"].Value;
                continue;
            }

            var row = PlaceRow().Match(line);
            if (row.Success)
            {
                string name = row.Groups["name"].Value;
                bool edge = name.EndsWith(EdgeMark, StringComparison.Ordinal);
                places.Add(new ListedPlace(
                    row.Groups["id"].Value, edge ? name[..^EdgeMark.Length] : name, region!, edge, row.Groups["placed"].Value, row.Groups["slice"].Value));
            }
        }

        return places;
    }

    private const string EdgeMark = " (**edge place**)";

    /// <summary>The lines from the heading <paramref name="heading"/> up to the next heading of its level.</summary>
    private static IEnumerable<string> Section(string heading) =>
        Lines.SkipWhile(l => l != heading).Skip(1).TakeWhile(l => !l.StartsWith("## ", StringComparison.Ordinal));

    private static List<(string Place, string? Date)> Stops(string stops) =>
        stops == "Various" ? [] : stops.Split(" → ").Select(s => Stop().Match(s)).Select(m =>
        {
            Assert.True(m.Success, $"'{stops}' has a stop that isn't a place id with an optional date.");
            return (m.Groups["place"].Value, m.Groups["date"].Success ? m.Groups["date"].Value : null);
        }).ToList();

    [GeneratedRegex(@"^### (?<name>.+) \(`(?<id>[a-z-]+)`\)$")]
    private static partial Regex RegionHeading();

    [GeneratedRegex(@"^\| `(?<id>[a-z-]+)` \| (?<name>[^|]+?) \| (?<placed>[^|]+?) \| ?(?<slice>[^|]*?) ?\| [^|]+ \|$")]
    private static partial Regex PlaceRow();

    [GeneratedRegex(@"^\| `(?<from>[a-z-]+)` \| `(?<to>[a-z-]+)` \| (?<way>road|straight) \| `(?<terrain>[a-z]+)` \| (?<danger>[0-9]) \| [0-9.]+ \|$")]
    private static partial Regex RouteRow();

    [GeneratedRegex(@"^\| [0-9]+ \| [^|]+ \| (?<stops>[^|]+) \| [^|]+ \|$")]
    private static partial Regex JourneyRow();

    [GeneratedRegex(@"^\| (?<who>[^|`]+) \| (?<stops>`[^|]+|Various) \| (?<reason>[^|]+) \|$")]
    private static partial Regex UncalibratedRow();

    [GeneratedRegex(@"^`(?<place>[a-z-]+)`(?: \((?<date>[0-9]+ [A-Za-z]+ [0-9]+)\))?$")]
    private static partial Regex Stop();
}

/// <summary>
/// A place in the reviewed list: its id, name and region, whether it is an edge place, how it is placed ("`Name`" in
/// the place layer, perhaps ", off the road", or "by hand: ..."), and which slices have it ("M1", "M2, M3" or "").
/// </summary>
internal sealed record ListedPlace(string Id, string Name, string Region, bool Edge, string Placed, string Slices);

/// <summary>A route in the reviewed list. <see cref="Way"/> is "road" or "straight".</summary>
internal sealed record ListedRoute(string From, string To, string Way, string Terrain, int Danger);
