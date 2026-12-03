using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone-3 scenario, tests/LotrTactics.Tests/Fixtures/rohan-and-the-ents/scenarios/rohan-and-the-ents.json (spec "Map and scenario data"): its path, its
/// factions' ids, the dates of its ticks, and ways to play it with anchors settled.
/// </summary>
internal static class RohanAndTheEnts
{
    public const string Rohan = "rohan";

    public const string FreePeoples = "free-peoples";

    public const string Isengard = "isengard";

    public const string Fangorn = "fangorn";

    public static string ScenarioPath { get; } = RepoPaths.Fixture("rohan-and-the-ents", "scenarios", "rohan-and-the-ents.json");

    public static Scenario Scenario { get; } = ScenarioFile.Load(ScenarioPath);

    /// <summary>
    /// Plays <paramref name="scenario"/> (the milestone's, if null) at <paramref name="seed"/> with Fate settling each
    /// anchor in <paramref name="settled"/> from the start: raised to certain if it fires, lowered to nothing if not. The
    /// fate budget is widened to pay for it, so only the anchors named are touched.
    /// </summary>
    public static Run Play(ulong seed, params (string Anchor, bool Fires)[] settled) => Play(Scenario, seed, settled);

    /// <summary>As <see cref="Play(ulong, ValueTuple{string, bool}[])"/>, on another scenario built from the milestone's.</summary>
    public static Run Play(Scenario scenario, ulong seed, params (string Anchor, bool Fires)[] settled) =>
        Run.Complete(Settling(scenario, settled), seed, Placements(settled));

    /// <summary>
    /// Plays the scenario at <paramref name="seed"/> as <see cref="Play(ulong, ValueTuple{string, bool}[])"/> does, but
    /// only until <paramref name="anchor"/> has rolled or the run is over, and returns the run as it stands then.
    /// </summary>
    public static Run PlayUntilRolled(string anchor, ulong seed, params (string Anchor, bool Fires)[] settled)
    {
        var run = Run.Start(Settling(Scenario, settled), seed, Placements(settled));
        while (!run.IsOver && !run.AnchorRolls.Any(r => r.Anchor == anchor))
        {
            run.SimulateTick();
        }

        return run;
    }

    /// <summary>
    /// Plays the scenario at <paramref name="seed"/> as <see cref="Play(ulong, ValueTuple{string, bool}[])"/> does, but
    /// only for its first <paramref name="days"/> days, or until the run is over, and returns the run as it stands then.
    /// </summary>
    public static Run PlayUntilTick(ulong seed, int days, params (string Anchor, bool Fires)[] settled) =>
        PlayUntilTick(Scenario, seed, days, settled);

    /// <summary>As <see cref="PlayUntilTick(ulong, int, ValueTuple{string, bool}[])"/>, on another scenario built from the milestone's.</summary>
    public static Run PlayUntilTick(Scenario scenario, ulong seed, int days, params (string Anchor, bool Fires)[] settled)
    {
        var run = Run.Start(Settling(scenario, settled), seed, Placements(settled));
        for (int day = 0; day < days && !run.IsOver; day++)
        {
            run.SimulateTick();
        }

        return run;
    }

    /// <summary>The date of <paramref name="tick"/>, as the scenario's calendar writes it: tick 0 is 30 February 3019.</summary>
    public static string DateOf(int tick)
    {
        var date = Scenario.Start;
        for (int i = 0; i < tick; i++)
        {
            date = Scenario.Calendar.NextDay(date);
        }

        return Scenario.Calendar.Format(date);
    }

    private static Scenario Settling(Scenario scenario, (string Anchor, bool Fires)[] settled) =>
        settled.Length == 0 ? scenario : scenario with { Fate = new FateRules(Budget: 1000, new PercentagePrice(CostPer10Points: 1)) };

    private static Placement[] Placements((string Anchor, bool Fires)[] settled) =>
        [.. settled.Select(s => new Placement(s.Anchor, s.Fires ? +100 : -100, Tick: 0))];
}
