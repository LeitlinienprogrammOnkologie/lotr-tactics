namespace LotrTactics.Core.Scenarios;

/// <summary>
/// How far companies see (design §9). Its shape:
/// <code>
/// "detection": {
///   "reach": 1   // travel days along the routes from a place that a company there sees, and is seen from; 0 or more
/// }
/// </code>
/// A scenario without "detection" has a reach of 0: a company sees only those at its place or on its route.
/// </summary>
public static partial class ScenarioFile
{
    private static decimal DetectionReach(DetectionData? data) =>
        data is null ? 0
        : data.Reach >= 0 ? data.Reach
        : throw new FormatException($"detection.reach must be 0 or more, but is {data.Reach}.");

    private sealed record DetectionData(decimal Reach);
}
