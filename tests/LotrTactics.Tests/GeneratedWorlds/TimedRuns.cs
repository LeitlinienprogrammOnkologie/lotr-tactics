using System.Diagnostics;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GeneratedWorlds;

/// <summary>Runs played one after another for the time they take.</summary>
internal static class TimedRuns
{
    /// <summary>Plays <paramref name="runs"/> runs of <paramref name="scenario"/>, the first with <paramref name="firstSeed"/> and each with the next seed.</summary>
    public static void Play(Scenario scenario, int firstSeed, int runs)
    {
        for (int i = 0; i < runs; i++)
        {
            Run.Complete(scenario, (ulong)(firstSeed + i));
        }
    }

    /// <summary>
    /// Plays runs of the reference batch's scenario and of the generated world that aren't timed. What a run takes settles once
    /// the runtime has seen enough of them to compile the code for speed, which in the world's takes more than 40.
    /// </summary>
    public static void LetThemSettle(Scenario reference, Scenario world)
    {
        Play(reference, firstSeed: 1, runs: 2000);
        Play(world, firstSeed: 1, runs: 200);
    }

    /// <summary>The CPU time this process spends on <paramref name="action"/>. The system counts it in steps of some 16 ms.</summary>
    public static TimeSpan CpuTime(Action action)
    {
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;
        action();
        process.Refresh();
        return process.TotalProcessorTime - before;
    }
}
