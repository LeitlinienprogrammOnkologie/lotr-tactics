using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.Runs;

/// <summary>Simulating a run several ticks at a time.</summary>
internal static class RunTicks
{
    /// <summary>Simulates the next <paramref name="ticks"/> ticks of <paramref name="run"/>, one after another.</summary>
    public static void SimulateTicks(this Run run, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            run.SimulateTick();
        }
    }
}
