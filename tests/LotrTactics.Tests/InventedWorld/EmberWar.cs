using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Build;

namespace LotrTactics.Tests.InventedWorld;

/// <summary>
/// The invented test world (spec "Invented test world", ADR-0008), tests/LotrTactics.Tests/Fixtures/the-ember-war/: a
/// small setting from no book, on its own map and its own calendar, the Lantern Count. Three sides: the Crown (the
/// faction Vellmark) and the Marches (the Sorrin Marches) are allies against the Ashen Horde (the Cinderhorde), hostile
/// to both. Quillmere starts neutral, leaning a little to both allies. Partway through, the captive Margrave's bargain
/// turns the Marches against the Crown and makes peace between the Marches and the horde. Fate's points are priced by the
/// odds, and the war's one hinge is the smoke at Scorchgate (<see cref="EmberWarFateTests"/>).
/// </summary>
/// <remarks>
/// It proves the engine knows no setting and no fixed pair of sides. Each later generic mechanic adds a case to it.
/// </remarks>
internal static class EmberWar
{
    public const string Vellmark = "vellmark";

    public const string Sorrin = "sorrin";

    public const string Cinderhorde = "cinderhorde";

    public const string Quillmere = "quillmere";

    public static readonly Side Crown = new("crown", "the Crown");

    public static readonly Side Marches = new("marches", "the Marches");

    public static readonly Side Ashen = new("ashen", "the Ashen Horde");

    public static string ScenarioPath { get; } = RepoPaths.Fixture("the-ember-war", "scenarios", "the-ember-war.json");

    public static Scenario Scenario { get; } = ScenarioFile.Load(ScenarioPath);

    /// <summary>
    /// The world with its scenario file's text changed by <paramref name="edit"/>, for a case that needs a control: the
    /// same war with one thing different. The map and calendar are read as they are.
    /// </summary>
    public static Scenario With(Func<string, string> edit)
    {
        string path = Path.GetFullPath(ScenarioPath);
        string text = edit(File.ReadAllText(path));
        return ScenarioFile.Parse(path, file => Path.GetFullPath(file) == path ? text : File.ReadAllText(file));
    }

    /// <summary>The world played to its end at <paramref name="seed"/>.</summary>
    public static Run Play(ulong seed = 1) => Run.Complete(Scenario, seed);

    /// <summary>
    /// The world (or <paramref name="scenario"/>, a changed one) played at <paramref name="seed"/> until
    /// <paramref name="until"/> holds after a day, or the run is over.
    /// </summary>
    public static Run PlayUntil(Func<Run, bool> until, ulong seed = 1, Scenario? scenario = null)
    {
        var run = Run.Start(scenario ?? Scenario, seed);
        while (!run.IsOver && !until(run))
        {
            run.SimulateTick();
        }

        return run;
    }

    /// <summary>The world played at <paramref name="seed"/> for its first <paramref name="days"/> days.</summary>
    public static Run PlayDays(int days, ulong seed = 1)
    {
        var run = Run.Start(Scenario, seed);
        for (int day = 0; day < days && !run.IsOver; day++)
        {
            run.SimulateTick();
        }

        return run;
    }

    /// <summary>The armies standing at <paramref name="place"/>, each with the side it fights for as the run stands.</summary>
    public static List<(string Army, Side Side, int Strength)> ArmiesAt(Run run, string place) =>
        [.. run.Armies.Where(a => a.Position == new AtPlace(place)).Select(a => (a.Id, run.SideOfFaction(a.Faction), a.Strength))];
}
