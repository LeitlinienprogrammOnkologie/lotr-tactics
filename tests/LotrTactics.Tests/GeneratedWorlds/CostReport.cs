using System.Diagnostics;
using System.Globalization;
using System.Text;
using LotrTactics.Core.Numerics;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;
using Xunit.Abstractions;

namespace LotrTactics.Tests.GeneratedWorlds;

/// <summary>
/// Reports what a run of the generated world costs at one, two and four times the planned world's size, and at one and
/// four times half a year, with the growth of each cost as an exponent (design §15): a cost that grows with the square of
/// the size has exponent 2 on any machine. It also says how many times the reference batch, the road to Rivendell's 1,000
/// runs timed just before, 1,000 half-year runs of the world would take.
/// </summary>
/// <remarks>
/// <para>
/// It is run when asked for, by itself so that no other test shares its process's time, with the environment variable
/// LOTR_TACTICS_REPORT set to 1 (<see cref="ReportFactAttribute"/>):
/// <c>dotnet test tests/LotrTactics.Tests -c Release --filter "FullyQualifiedName~CostReport" --logger "console;verbosity=detailed"</c>.
/// </para>
/// <para>
/// Times are the process's CPU time, not the clock's, so other programs on the machine disturb them less. They still do
/// a little, through the caches and the processor's speed, and only the counts are the same every time.
/// </para>
/// </remarks>
public class CostReport(ITestOutputHelper output)
{
    private const int HalfYear = 182;

    private const int BatchRuns = 1000;

    /// <summary>
    /// The least CPU time to measure a run by, playing it again until it has taken that long: the system counts CPU time
    /// in steps of some 16 ms.
    /// </summary>
    private static readonly TimeSpan Enough = TimeSpan.FromSeconds(1.5);

    [ReportFact]
    public void WhatARunCostsByTheSizeOfItsWorldAndByItsLength()
    {
        var road = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);
        var planned = GeneratedWorld.Load(seed: 1, size: 1, HalfYear);
        Play(road, runs: 200);      // the times settle once the runtime has compiled the code for speed
        Play(planned, runs: 1);

        var reference = CpuTime(() => Play(road, BatchRuns));
        var size1 = Cost.Of(planned);
        var size2 = Cost.Of(GeneratedWorld.Load(seed: 1, size: 2, HalfYear));
        var size4 = Cost.Of(GeneratedWorld.Load(seed: 1, size: 4, HalfYear));
        var length4 = Cost.Of(GeneratedWorld.Load(seed: 1, size: 1, 4 * HalfYear));

        var report = new StringBuilder();
        report.AppendLine("What a day costs by the world's size, over half a year, and the exponent it grows with:");
        Table(report, [(1, size1), (2, size2), (4, size4)], per: HalfYear);
        report.AppendLine().AppendLine("What a run costs by its length in half years, at size 1, and the exponent it grows with:");
        Table(report, [(1, size1), (4, length4)], per: 1);
        double batch = BatchRuns * size1.Cpu.TotalSeconds;
        report.AppendLine().AppendLine(
            CultureInfo.InvariantCulture,
            $"The reference batch took {reference.TotalSeconds:0.00} s of CPU time. {BatchRuns} half-year runs at size 1 would take {batch:0} s, {batch / reference.TotalSeconds:0} times as long.");
        output.WriteLine(report.ToString());
    }

    /// <summary>
    /// A line for each cost: what each of <paramref name="columns"/> costs for each one of <paramref name="per"/>, and the
    /// exponent of its growth from each column to the next.
    /// </summary>
    /// <param name="columns">The costs, each with how many times as large or long as the first its world is.</param>
    private static void Table(StringBuilder report, (int Scale, Cost Cost)[] columns, int per)
    {
        report.Append("".PadRight(20)).AppendJoin("", columns.Select(c => $"{c.Scale}x".PadLeft(14)));
        report.AppendJoin("", columns.Zip(columns.Skip(1), (from, to) => $"{from.Scale}x to {to.Scale}x".PadLeft(12))).AppendLine();
        for (int line = 0; line < columns[0].Cost.Lines.Count; line++)
        {
            double[] costs = [.. columns.Select(c => c.Cost.Lines[line].Value / per)];
            report.Append(columns[0].Cost.Lines[line].Name.PadRight(20));
            report.AppendJoin("", costs.Select(c => c.ToString("0.0", CultureInfo.InvariantCulture).PadLeft(14)));
            for (int next = 1; next < costs.Length; next++)
            {
                double growth = Maths.Log(costs[next] / costs[next - 1]) / Maths.Log((double)columns[next].Scale / columns[next - 1].Scale);
                report.Append(growth.ToString("0.00", CultureInfo.InvariantCulture).PadLeft(12));
            }

            report.AppendLine();
        }
    }

    private static void Play(Scenario scenario, int runs)
    {
        for (int seed = 1; seed <= runs; seed++)
        {
            Run.Complete(scenario, (ulong)seed);
        }
    }

    /// <summary>The CPU time this process spends on <paramref name="action"/>.</summary>
    private static TimeSpan CpuTime(Action action)
    {
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;
        action();
        process.Refresh();
        return process.TotalProcessorTime - before;
    }

    /// <summary>What a run costs.</summary>
    /// <param name="Lines">Its CPU time, what it allocates and its work counts, by name.</param>
    private sealed record Cost(TimeSpan Cpu, IReadOnlyList<(string Name, double Value)> Lines)
    {
        /// <summary>What the run of seed 1 of <paramref name="scenario"/> costs.</summary>
        public static Cost Of(Scenario scenario)
        {
            Run? run = null;
            var spent = TimeSpan.Zero;
            int times = 0;
            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            for (; spent < Enough; times++)
            {
                spent += CpuTime(() => run = Run.Complete(scenario, seed: 1));
            }

            double allocated = (double)(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore) / times;
            var cpu = spent / times;
            return new Cost(
                cpu,
                [
                    ("CPU ms", cpu.TotalMilliseconds),
                    ("Allocated MB", allocated / (1024 * 1024)),
                    .. WorkCountList.Of(run!.Work).Select(c => (c.Name, (double)c.Count)),
                ]);
        }
    }
}
