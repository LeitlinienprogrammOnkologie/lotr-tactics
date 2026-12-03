using LotrTactics.Core.Placements;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>Playing a run on after its ending (design §10, ADR-0003, amended), as a viewer may on request.</summary>
public sealed partial class Run
{
    /// <summary>
    /// How many days the run has been played on past its ending (<see cref="PlayOn"/>): 0 until then. It is an input of the
    /// run, as Fate's are (<see cref="FateInputs"/>): together with them, it replays the run exactly (ADR-0004).
    /// </summary>
    public int DaysPlayedOn { get; private set; }

    /// <summary>The tick the run ended on, once it is over.</summary>
    private int EndedOn => Tick - DaysPlayedOn;

    /// <summary>
    /// Plays the run on by a day after its ending: moves on to the next day and simulates it as <see cref="SimulateTick"/>
    /// would have, had nothing ended the run. No ending is checked again, so the run stays ended as it was
    /// (<see cref="EndedBy"/>), and Fate stays closed: nothing she placed shifts an anchor that rolls from here on. A war
    /// that had no verdict can still be given one by a verdict condition.
    /// </summary>
    /// <exception cref="InvalidOperationException">The run is not over.</exception>
    public void PlayOn()
    {
        if (!IsOver)
        {
            throw new InvalidOperationException($"The run has not ended by tick {Tick}, so it cannot be played on past its ending.");
        }

        DaysPlayedOn++;
        MoveToNextDay();
        SimulateDay();
    }

    /// <summary>
    /// Plays a run from its start date until it ends, with Fate making <paramref name="fate"/>, each on its tick, and then on
    /// for <paramref name="daysPlayedOn"/> days (<see cref="PlayOn"/>).
    /// </summary>
    /// <exception cref="FateException">An input cannot be made in the scenario, as for <see cref="Start(Scenario, ulong, IReadOnlyList{FateInput})"/>.</exception>
    public static Run Complete(Scenario scenario, ulong seed, IReadOnlyList<FateInput> fate, int daysPlayedOn)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(daysPlayedOn);
        var run = Complete(scenario, seed, fate);
        for (int day = 0; day < daysPlayedOn; day++)
        {
            run.PlayOn();
        }

        return run;
    }
}
