using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The ending rule (design §10, ADR-0003), which applies to every run, over any number of sides: once a side has no
/// active characters, a last stand of <paramref name="LastStandDays"/> days opens, and if it closes with the side still
/// empty, the side has fallen. Once only one side still stands, it wins if it has active characters, and otherwise, as
/// when every side falls, the run is a draw. A run in which no character changes state
/// for <paramref name="StallDays"/> days ends as undecided. The scenario sets the lengths, which are tuning values
/// (design §16), and the closing entries. Its end conditions add to the rule and never replace it.
/// </summary>
/// <param name="LastStandDays">
/// How many days after the one a side loses its last active character its last stand closes: 0 closes it that same day.
/// </param>
/// <param name="StallDays">How many days after the last change of state, or the start, the stall rule ends the run.</param>
public sealed record EndingRule(int LastStandDays, int StallDays)
{
    /// <summary>The id a run ends by when every side falls, or the one side left standing has no active character.</summary>
    public const string Draw = "draw";

    /// <summary>The id a run ends by when the stall rule ends it.</summary>
    public const string Undecided = "undecided";

    /// <summary>The rule of a scenario that sets no lengths: a last stand of 90 days, and the stall rule after 365.</summary>
    public static EndingRule Default { get; } = new(LastStandDays: 90, StallDays: 365);

    /// <summary>
    /// The scenario's declared sides, in declaration order, any of which the rule can leave standing (set when the
    /// scenario is read). None for <see cref="Default"/>.
    /// </summary>
    public IReadOnlyList<Side> Sides { get; init; } = [];

    /// <summary>
    /// Every id the ending rule can end a run by, which no end condition of a scenario may take: each side's win
    /// (<see cref="Wins"/>) in declaration order, then <see cref="Draw"/> and <see cref="Undecided"/>.
    /// </summary>
    public IReadOnlyList<string> Endings => [.. Sides.Select(Wins), Draw, Undecided];

    /// <summary>The closing entries of the ways the rule ends a run.</summary>
    public EndingTemplates Templates { get; init; } = EndingTemplates.None;

    /// <summary>The id a run ends by when <paramref name="side"/> wins: its id and <c>-wins</c>, such as <c>west-wins</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="side"/> is neutral, which never wins.</exception>
    public static string Wins(Side side)
    {
        ArgumentNullException.ThrowIfNull(side);
        return side.IsNeutral
            ? throw new ArgumentOutOfRangeException(nameof(side), side, "Neutral is no side, and never wins.")
            : $"{side.Id}-wins";
    }

    /// <summary>The closing entry for the ending with the id <paramref name="ending"/>, one of <see cref="Endings"/>.</summary>
    public ChronicleTemplate? TemplateOf(string ending) =>
        ending switch
        {
            Draw => Templates.Draw,
            Undecided => Templates.Undecided,
            _ => WinnerOf(ending) is { } side
                ? Templates.Wins.GetValueOrDefault(side.Id)
                : throw new ArgumentOutOfRangeException(nameof(ending), ending, "The ending rule has no such ending."),
        };

    /// <summary>The side whose win (<see cref="Wins"/>) the ending with the id <paramref name="ending"/> is, or null if it is no side's.</summary>
    public Side? WinnerOf(string ending) => Sides.FirstOrDefault(s => string.Equals(Wins(s), ending, StringComparison.Ordinal));
}

/// <summary>
/// The closing entries of the ending rule, each with the slot <c>{date}</c>. A scenario needs those its runs can reach
/// before a date end condition ends them (see <c>ScenarioFile</c>).
/// </summary>
/// <param name="Draw">A last stand has closed with no one, and no side left standing has anyone either.</param>
/// <param name="Undecided">No character has changed state for as long as the stall rule waits.</param>
public sealed record EndingTemplates(ChronicleTemplate? Draw = null, ChronicleTemplate? Undecided = null)
{
    public static EndingTemplates None { get; } = new();

    /// <summary>
    /// Each side's own closing entry for its win, by the side's id (<c>sides[].templates.wins</c>): a last stand has
    /// closed with no one, leaving this side the only one standing, with someone left. Only those the scenario gives.
    /// </summary>
    public IReadOnlyDictionary<string, ChronicleTemplate> Wins { get; init; } = new Dictionary<string, ChronicleTemplate>(StringComparer.Ordinal);
}
