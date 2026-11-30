using LotrTactics.Core.Contests;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's contest curve (design §9, §16). Its shape:
/// <code>
/// "contests": {
///   "steepness": 0.5   // how sharply a contest's chance rises with the rating difference, more than 0
/// }
/// </code>
/// A scenario without "contests" settles them on <see cref="ContestCurve.Default"/>.
/// </summary>
public static partial class ScenarioFile
{
    private static ContestCurve ContestCurve(ContestsData? data) =>
        data is null ? Contests.ContestCurve.Default
        : data.Steepness > 0 ? new ContestCurve(data.Steepness)
        : throw new FormatException($"contests.steepness must be more than 0, but is {data.Steepness}.");

    private sealed record ContestsData(double Steepness);
}
