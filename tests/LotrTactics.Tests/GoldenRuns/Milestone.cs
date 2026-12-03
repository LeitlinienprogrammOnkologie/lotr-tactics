using LotrTactics.Core.Incidents;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>The milestone-1 scenario, tests/LotrTactics.Tests/Fixtures/road-to-rivendell/scenarios/road-to-rivendell.json, and ways to play it with anchors settled.</summary>
internal static class Milestone
{
    public const string FreePeoples = "free-peoples";

    public const string Mordor = "mordor";

    public static Scenario Scenario { get; } = ScenarioFile.Load(RoadToRivendellTests.ScenarioPath);

    /// <summary>The Nine: the Lord of the Nazgûl and the eight other Black Riders.</summary>
    public static IReadOnlyList<string> Nine { get; } =
        ["witch-king", .. Enumerable.Range(1, 8).Select(n => $"black-rider-{n}")];

    /// <summary>
    /// Plays the scenario at <paramref name="seed"/> with Fate settling each anchor in <paramref name="settled"/> from the
    /// start: raised to certain if it fires, lowered to nothing if not. The fate budget is widened to pay for it, so
    /// only the anchors named are touched. Incidents are held off, settled anchors or not, so that what an anchor does
    /// is not muddied by colour drawn at random (design §4.1), and plays with and without anchors settled compare alike.
    /// </summary>
    public static Run Play(ulong seed, params (string Anchor, bool Fires)[] settled) =>
        Run.Complete(Settling(settled), seed, Placements(settled));

    /// <summary>
    /// Plays the scenario at <paramref name="seed"/> as <see cref="Play"/> does, but only until <paramref name="anchor"/>
    /// has rolled or the run is over, and returns the run as it stands then.
    /// </summary>
    public static Run PlayUntilRolled(string anchor, ulong seed, params (string Anchor, bool Fires)[] settled)
    {
        var run = Run.Start(Settling(settled), seed, Placements(settled));
        while (!run.IsOver && !run.AnchorRolls.Any(r => r.Anchor == anchor))
        {
            run.SimulateTick();
        }

        return run;
    }

    /// <summary>The texts of the run's chronicle entries, without their dates.</summary>
    public static List<string> Texts(Run run) =>
        [.. run.Chronicle.Entries.Select(e => e.Text[(e.Text.IndexOf(": ", StringComparison.Ordinal) + 2)..])];

    private static Scenario Settling((string Anchor, bool Fires)[] settled) =>
        Scenario with
        {
            Fate = settled.Length == 0 ? Scenario.Fate : new FateRules(Budget: 1000, new PercentagePrice(CostPer10Points: 1)),
            Incidents = IncidentRules.None,
        };

    private static Placement[] Placements((string Anchor, bool Fires)[] settled) =>
        [.. settled.Select(s => new Placement(s.Anchor, s.Fires ? +100 : -100, Tick: 0))];
}
