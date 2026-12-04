namespace LotrTactics.Core.Scenarios;

/// <summary>
/// How far companies see (design §9), and which of their sightings the chronicle writes (§11, <see cref="SightingNews"/>).
/// Its shape:
/// <code>
/// "detection": {
///   "reach": 1,               // travel days along the routes from a place that a company there sees, and is seen from; 0 or more
///   "newsAgainAfterDays": 1,  // optional, 0 or more, 1 if left out: how many days a faction goes without seeing a company
///                             // before a sighting of it where the faction last saw it is news, and written, again
///   "chronicled": "all"       // optional, "all" or "hostile", "all" if left out: whether the chronicle writes the news of
///                             // every company seen, or only of those on a side hostile to the faction that saw them
/// }
/// </code>
/// A scenario without "detection" has a reach of 0: a company sees only those at its place or on its route. It, or a value
/// left out, writes the sightings <see cref="SightingNews.Default"/> does. Every sighting renews its faction's beliefs
/// whatever the last two say, so they change only the chronicle's lines.
/// </summary>
public static partial class ScenarioFile
{
    private static decimal DetectionReach(DetectionData? data) =>
        data is null ? 0
        : data.Reach >= 0 ? data.Reach
        : throw new FormatException($"detection.reach must be 0 or more, but is {data.Reach}.");

    private static SightingNews SightingNews(DetectionData? data)
    {
        var news = Scenarios.SightingNews.Default;
        return data is null
            ? news
            : news with
            {
                NewsAgainAfterDays = data.NewsAgainAfterDays switch
                {
                    null => news.NewsAgainAfterDays,
                    >= 0 => data.NewsAgainAfterDays.Value,
                    _ => throw new FormatException($"detection.newsAgainAfterDays must be 0 or more, but is {data.NewsAgainAfterDays}."),
                },
                HostileOnly = data.Chronicled switch
                {
                    null or "all" => false,
                    "hostile" => true,
                    _ => throw new FormatException($"detection.chronicled must be \"all\" or \"hostile\", but is \"{data.Chronicled}\"."),
                },
            };
    }

    private sealed record DetectionData(decimal Reach, int? NewsAgainAfterDays = null, string? Chronicled = null);
}
