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
    /// Plays <paramref name="runs"/> runs of <paramref name="scenario"/> each until it has its verdict, or to its end if nothing
    /// decides its war before, the first with <paramref name="firstSeed"/> and each with the next seed.
    /// </summary>
    public static void PlayToVerdicts(Scenario scenario, int firstSeed, int runs)
    {
        for (int i = 0; i < runs; i++)
        {
            Run.CompleteToVerdict(scenario, (ulong)(firstSeed + i), []);
        }
    }

    /// <summary>
    /// Plays runs of the reference batch's scenario and of the generated world that aren't timed. What a run takes settles once
    /// the runtime has seen enough of them to compile the code for speed, which in the world's takes more than 40.
    /// </summary>
    public static void LetThemSettle(Scenario reference, Scenario world) => LetThemSettle(reference, (first, runs) => Play(world, first, runs));

    /// <summary>As <see cref="LetThemSettle(Scenario, Scenario)"/>, with the world's runs played by <paramref name="play"/>.</summary>
    public static void LetThemSettle(Scenario reference, Action<int, int> play)
    {
        Play(reference, firstSeed: 1, runs: 2000);
        play(1, 200);
    }

    /// <summary>
    /// The CPU time of the reference batch and of a world's runs, timed in <paramref name="turns"/> turns: in each, the whole
    /// reference batch of <paramref name="referenceRuns"/> runs, then <paramref name="runsATurn"/> of the world's played by
    /// <paramref name="play"/> from a first seed, other seeds each time. Whatever else the machine does then weighs on both alike.
    /// </summary>
    /// <returns>The time of all the turns' reference batches, and of all the world's runs.</returns>
    public static (TimeSpan Reference, TimeSpan Runs) InTurns(Scenario reference, int referenceRuns, int turns, int runsATurn, Action<int, int> play)
    {
        var referenceTime = TimeSpan.Zero;
        var runsTime = TimeSpan.Zero;
        for (int turn = 0; turn < turns; turn++)
        {
            referenceTime += CpuTime(() => Play(reference, firstSeed: 1, referenceRuns));
            runsTime += CpuTime(() => play(1 + (turn * runsATurn), runsATurn));
        }

        return (referenceTime, runsTime);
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
