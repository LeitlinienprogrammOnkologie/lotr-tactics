using LotrTactics.Core.Incidents;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone-2 scenario, tests/LotrTactics.Tests/Fixtures/helms-deep/scenarios/helms-deep.json (spec "Map and scenario data"), and ways to play it with
/// anchors settled.
/// </summary>
internal static class HelmsDeep
{
    public const string Rohan = "rohan";

    public const string FreePeoples = "free-peoples";

    public const string Isengard = "isengard";

    public const string Fangorn = "fangorn";

    public static string ScenarioPath { get; } = RepoPaths.Fixture("helms-deep", "scenarios", "helms-deep.json");

    public static Scenario Scenario { get; } = ScenarioFile.Load(ScenarioPath);

    /// <summary>
    /// Plays <paramref name="scenario"/> (the milestone's, if null) at <paramref name="seed"/> with Fate settling each
    /// anchor in <paramref name="settled"/> from the start: raised to certain if it fires, lowered to nothing if not. The
    /// fate budget is widened to pay for it, so only the anchors named are touched. Incidents are held off, settled
    /// anchors or not, so that what an anchor does is not muddied by colour drawn at random (design §4.1), and plays with
    /// and without anchors settled compare alike.
    /// </summary>
    public static Run Play(ulong seed, params (string Anchor, bool Fires)[] settled) =>
        Run.Complete(Settling(Scenario, settled), seed, Placements(settled));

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
    public static Run PlayUntilTick(ulong seed, int days, params (string Anchor, bool Fires)[] settled)
    {
        var run = Run.Start(Settling(Scenario, settled), seed, Placements(settled));
        for (int day = 0; day < days && !run.IsOver; day++)
        {
            run.SimulateTick();
        }

        return run;
    }

    /// <summary>The date of <paramref name="tick"/>, as the scenario's calendar writes it.</summary>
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
        scenario with
        {
            Fate = settled.Length == 0 ? scenario.Fate : new FateRules(Budget: 1000, new PercentagePrice(CostPer10Points: 1)),
            Incidents = IncidentRules.None,
        };

    private static Placement[] Placements((string Anchor, bool Fires)[] settled) =>
        [.. settled.Select(s => new Placement(s.Anchor, s.Fires ? +100 : -100, Tick: 0))];
}
