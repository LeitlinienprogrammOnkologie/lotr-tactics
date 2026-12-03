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
