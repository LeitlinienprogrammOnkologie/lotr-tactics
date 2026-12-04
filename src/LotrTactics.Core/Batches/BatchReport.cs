using System.Globalization;
using System.Text;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Batches;

/// <summary>What a batch of runs of one scenario came to. It is plain data (ADR-0004).</summary>
/// <param name="Scenario">The scenario's name.</param>
/// <param name="Seeds">The seeds played, one run each.</param>
/// <param name="Anchors">Every anchor of the scenario, in scenario order, including those that never rolled.</param>
/// <param name="Endings">
/// Every end condition of the scenario, in scenario order, including those no run ended on. Any other way a run ended,
/// by the ending rule, comes after them, in the order the seeds first met it.
/// </param>
public sealed record BatchReport(
    string Scenario,
    SeedRange Seeds,
    IReadOnlyList<AnchorTally> Anchors,
    IReadOnlyList<EndingTally> Endings)
{
    private const string ColumnGap = "   ";

    /// <summary>The runs stopped at their verdicts, which have no ending, or null if none was.</summary>
    public StoppedTally? Stopped { get; init; }

    /// <summary>
    /// Every verdict condition of the scenario, in scenario order, with the number of runs it decided, then the endings that
    /// gave a verdict themselves (design §10), in the order the seeds first met them, and last the runs with no verdict. Empty
    /// when the scenario lists no verdicts.
    /// </summary>
    public IReadOnlyList<VerdictTally> Verdicts { get; init; } = [];

    /// <summary>
    /// Every place on the scenario's map, in map order, with the number of runs in which it changed owner at least once.
    /// Empty when the scenario fields no army, neither from the start nor by an anchor.
    /// </summary>
    public IReadOnlyList<PlaceCaptureTally> Captures { get; init; } = [];

    /// <summary>
    /// Every army the scenario fields, in scenario order and then those anchors add, in anchor order, with the number of
    /// runs in which it was broken at least once: it retreated, routed or was destroyed in a battle, or an anchor removed
    /// it. Removal is also counted apart.
    /// </summary>
    public IReadOnlyList<BrokenArmyTally> BrokenArmies { get; init; } = [];

    /// <summary>
    /// Every faction of the scenario, in scenario order, with the number of runs that ended with it on each side, that
    /// saw it change side, and that saw its leader succeeded. Empty when no faction has a leader and no run moved a
    /// faction's disposition.
    /// </summary>
    public IReadOnlyList<FactionSideTally> Sides { get; init; } = [];

    /// <summary>
    /// The scenario's sides, in declaration order, whose names head the columns of the sides tally (<see cref="Sides"/>).
    /// Empty when that is.
    /// </summary>
    public IReadOnlyList<Side> DeclaredSides { get; init; } = [];

    /// <summary>
    /// Every incident of the scenario (design §4.1), in the scenario's order (the place incidents in the map's order of
    /// places, then the common ones), with the number of runs in which it happened at least once. Empty when the scenario
    /// has no incidents.
    /// </summary>
    public IReadOnlyList<IncidentTally> Incidents { get; init; } = [];

    /// <summary>
    /// The report as text: a line naming the scenario and the seeds, then a table of the anchors and a table of the
    /// endings, whose last row is the runs stopped at their verdicts, if any was, for a scenario with verdict conditions, a
    /// table of the verdicts, for a scenario with armies, a table of the places captured and a table of the armies broken, for a
    /// scenario where a faction has a leader or moves, a table of the sides, with a column for each of the scenario's
    /// sides, headed by its name, then one for neutral, and last, for a scenario with incidents, a table of the incidents. Each count is followed by its share of the batch's runs. Every line ends in "\n" on every
    /// platform.
    /// </summary>
    public string ToText()
    {
        var text = new StringBuilder();
        text.Append(Scenario).Append(": ").Append(Seeds.Count == 1
            ? string.Create(CultureInfo.InvariantCulture, $"1 run, seed {Seeds.First}")
            : string.Create(CultureInfo.InvariantCulture, $"{Seeds.Count} runs, seeds {Seeds.First} to {Seeds.Last}"));
        text.Append("\n\n");
        AppendTable(
            text,
            ["Anchor", "Rolled", "Fired", "Name"],
            Anchors.Select(a => new[] { a.Anchor, Share(a.Rolled), Share(a.Fired), a.Name }));
        text.Append('\n');
        AppendTable(
            text,
            ["Ending", "Runs", "First seed"],
            [
                .. Endings.Select(e => new[] { e.Ending, Share(e.Runs), Seed(e.FirstSeed) }),
                .. Stopped is { } stopped ? (string[][])[["stopped at its verdict", Share(stopped.Runs), Seed(stopped.FirstSeed)]] : [],
            ]);
        if (Verdicts.Count > 0)
        {
            text.Append('\n');
            AppendTable(
                text,
                ["Verdict", "Runs", "First seed", "Side"],
                Verdicts.Select(v => new[] { v.Verdict ?? "none", Share(v.Runs), Seed(v.FirstSeed), v.Side?.Name ?? "" }));
        }

        if (Captures.Count > 0)
        {
            text.Append('\n');
            AppendTable(
                text,
                ["Place", "Captured", "First seed", "Name"],
                Captures.Select(c => new[] { c.Place, Share(c.Runs), Seed(c.FirstSeed), c.Name }));
        }

        if (BrokenArmies.Count > 0)
        {
            text.Append('\n');
            AppendTable(
                text,
                ["Army", "Broken", "Removed", "First seed", "Name"],
                BrokenArmies.Select(b => new[] { b.Army, Share(b.Runs), Share(b.Removed), Seed(b.FirstSeed), b.Name }));
        }

        if (Sides.Count > 0)
        {
            text.Append('\n');
            AppendTable(
                text,
                ["Faction", .. DeclaredSides.Select(side => side.Name), "Neutral", "Changed side", "First seed", "Leader succeeded", "Name"],
                Sides.Select(s => (string[])
                [
                    s.Faction,
                    .. DeclaredSides.Select(side => Share(s.On(side.Id))),
                    Share(s.Neutral),
                    Share(s.ChangedSide),
                    Seed(s.FirstSeed),
                    Share(s.LeaderSucceeded),
                    s.Name,
                ]));
        }

        if (Incidents.Count > 0)
        {
            text.Append('\n');
            AppendTable(
                text,
                ["Incident", "Runs", "First seed", "Name"],
                Incidents.Select(i => new[] { i.Incident, Share(i.Runs), Seed(i.FirstSeed), i.Name }));
        }

        return text.ToString();
    }

    /// <summary>A first seed, or nothing if no run had one.</summary>
    private static string Seed(ulong? seed) => seed?.ToString(CultureInfo.InvariantCulture) ?? "";

    /// <summary>A number of runs and its share of the batch, such as "853 (85.3%)".</summary>
    private string Share(int runs) =>
        string.Create(CultureInfo.InvariantCulture, $"{runs} ({((double)runs / Seeds.Count).ToString("0.0%", CultureInfo.InvariantCulture)})");

    /// <summary>Writes a header and rows in columns, each but the last padded to its widest cell.</summary>
    private static void AppendTable(StringBuilder text, string[] header, IEnumerable<string[]> rows)
    {
        List<string[]> lines = [header, .. rows];
        var widths = Enumerable.Range(0, header.Length).Select(column => lines.Max(line => line[column].Length)).ToArray();
        foreach (var line in lines)
        {
            string row = string.Join(ColumnGap, line.Select((cell, column) => column == line.Length - 1 ? cell : cell.PadRight(widths[column])));
            text.Append(row.TrimEnd()).Append('\n');
        }
    }
}

/// <summary>In how many runs of a batch an anchor rolled, and in how many of those it fired.</summary>
/// <param name="Anchor">The anchor's id.</param>
/// <param name="Name">The anchor's name.</param>
public sealed record AnchorTally(string Anchor, string Name, int Rolled, int Fired);

/// <summary>In how many runs of a batch a place changed owner, once or more (design §9).</summary>
/// <param name="Place">The place's id.</param>
/// <param name="Name">The place's name.</param>
/// <param name="FirstSeed">The lowest seed in the batch whose run saw the place change owner, to replay it; null if none did.</param>
public sealed record PlaceCaptureTally(string Place, string Name, int Runs, ulong? FirstSeed);

/// <summary>
/// In how many runs of a batch an army was broken, once or more: it retreated, routed or was destroyed in a battle
/// (design §9), or an anchor removed it (design §4).
/// </summary>
/// <param name="Army">The army's id.</param>
/// <param name="Name">The army's name.</param>
/// <param name="FirstSeed">The lowest seed in the batch whose run saw the army broken, to replay it; null if none did.</param>
public sealed record BrokenArmyTally(string Army, string Name, int Runs, ulong? FirstSeed)
{
    /// <summary>Of <see cref="Runs"/>, those in which an anchor removed the army, kept apart from those it was broken in battle.</summary>
    public int Removed { get; init; }
}

/// <summary>
/// Where a faction stood at the end of the runs of a batch (design §5): in how many it ended on each of the scenario's
/// sides and neutral, in how many it changed side, once or more, and in how many its leader was succeeded, once or more.
/// </summary>
/// <param name="Faction">The faction's id.</param>
/// <param name="Name">The faction's name.</param>
/// <param name="OnSides">For each of the scenario's sides, in declaration order, the runs that ended with the faction on it.</param>
/// <param name="FirstSeed">The lowest seed in the batch whose run saw the faction change side, to replay it; null if none did.</param>
public sealed record FactionSideTally(
    string Faction, string Name, IReadOnlyList<SideRuns> OnSides, int Neutral, int ChangedSide, ulong? FirstSeed, int LeaderSucceeded)
{
    /// <summary>The runs that ended with the faction on the side with the id <paramref name="side"/>.</summary>
    /// <exception cref="KeyNotFoundException">The scenario declares no side with this id.</exception>
    public int On(string side) =>
        OnSides.FirstOrDefault(s => string.Equals(s.Side, side, StringComparison.Ordinal))?.Runs
        ?? throw new KeyNotFoundException($"The scenario declares no side '{side}'.");
}

/// <summary>How many runs of a batch ended with a faction on one side.</summary>
/// <param name="Side">The side's id.</param>
public sealed record SideRuns(string Side, int Runs);

/// <summary>In how many runs of a batch an incident happened, once or more (design §4.1).</summary>
/// <param name="Incident">The incident's id.</param>
/// <param name="Name">The incident's name.</param>
/// <param name="FirstSeed">The lowest seed in the batch whose run saw the incident happen, to replay it; null if none did.</param>
public sealed record IncidentTally(string Incident, string Name, int Runs, ulong? FirstSeed);

/// <summary>How many runs of a batch ended one way.</summary>
/// <param name="Ending">
/// What ended the runs, as <c>Run.EndedBy</c> gives it: the id of an end condition, or one of the ending rule's own
/// endings, such as "west-wins" or "undecided".
/// </param>
/// <param name="FirstSeed">The lowest seed in the batch whose run ended this way, to replay it; null if none did.</param>
public sealed record EndingTally(string Ending, int Runs, ulong? FirstSeed);

/// <summary>How many runs of a batch got one verdict (design §10), or none.</summary>
/// <param name="Verdict">
/// What decided the war, as <c>Verdict.Id</c> gives it: the id of a verdict condition, or of the ending that left one side
/// standing, such as "west-wins". Null for the runs with no verdict.
/// </param>
/// <param name="Side">The side the war was decided for, or null for the runs with no verdict.</param>
/// <param name="FirstSeed">The lowest seed in the batch whose run got this verdict, or none, to replay it; null if no run did.</param>
public sealed record VerdictTally(string? Verdict, Side? Side, int Runs, ulong? FirstSeed);

/// <summary>How many runs of a batch were stopped at their verdict (design §10), before anything ended them.</summary>
/// <param name="FirstSeed">The lowest seed in the batch whose run was, to replay it.</param>
public sealed record StoppedTally(int Runs, ulong FirstSeed);
