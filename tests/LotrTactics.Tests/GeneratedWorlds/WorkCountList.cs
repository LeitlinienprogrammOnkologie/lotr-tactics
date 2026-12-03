using LotrTactics.Core;

namespace LotrTactics.Tests.GeneratedWorlds;

internal static class WorkCountList
{
    /// <summary>
    /// Every count of <paramref name="work"/> by name, in the order <see cref="WorkCounts"/> declares them, so that a count
    /// added later is pinned and reported with the rest.
    /// </summary>
    public static IReadOnlyList<(string Name, long Count)> Of(WorkCounts work) =>
        [.. typeof(WorkCounts).GetConstructors().Single().GetParameters()
            .Select(p => (p.Name!, (long)typeof(WorkCounts).GetProperty(p.Name!)!.GetValue(work)!))];
}
