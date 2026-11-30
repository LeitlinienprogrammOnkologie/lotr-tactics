using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The ending rule (design §10, ADR-0003), which applies to every run: once a side has no active characters, a last
/// stand of <paramref name="LastStandDays"/> days opens, and if it closes with the side still empty, the other side wins,
/// or the run is a draw if the other side has no active characters either. A run in which no character changes state
/// for <paramref name="StallDays"/> days ends as undecided. The scenario sets the lengths, which are tuning values
/// (design §16), and the closing entries. Its end conditions add to the rule and never replace it.
/// </summary>
/// <param name="LastStandDays">
/// How many days after the one a side loses its last active character its last stand closes: 0 closes it that same day.
/// </param>
/// <param name="StallDays">How many days after the last change of state, or the start, the stall rule ends the run.</param>
public sealed record EndingRule(int LastStandDays, int StallDays)
{
    /// <summary>The id a run ends by (<c>Run.EndedBy</c>) when the good side wins.</summary>
    public const string GoodWins = "good-wins";

    /// <summary>The id a run ends by when the evil side wins.</summary>
    public const string EvilWins = "evil-wins";

    /// <summary>The id a run ends by when neither side has an active character left.</summary>
    public const string Draw = "draw";

    /// <summary>The id a run ends by when the stall rule ends it.</summary>
    public const string Undecided = "undecided";

    /// <summary>The rule of a scenario that sets no lengths: a last stand of 90 days, and the stall rule after 365.</summary>
    public static EndingRule Default { get; } = new(LastStandDays: 90, StallDays: 365);

    /// <summary>Every id the ending rule can end a run by, which no end condition of a scenario may take.</summary>
    public static IReadOnlyList<string> Endings { get; } = [GoodWins, EvilWins, Draw, Undecided];

    /// <summary>The closing entries of the ways the rule ends a run.</summary>
    public EndingTemplates Templates { get; init; } = EndingTemplates.None;

    /// <summary>The id a run ends by when <paramref name="side"/> wins.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="side"/> is neutral, which never wins.</exception>
    public static string Wins(Side side) =>
        side switch
        {
            Side.Good => GoodWins,
            Side.Evil => EvilWins,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Only the good side or the evil side can win."),
        };

    /// <summary>The closing entry for the ending with the id <paramref name="ending"/>, one of <see cref="Endings"/>.</summary>
    public ChronicleTemplate? TemplateOf(string ending) =>
        ending switch
        {
            GoodWins => Templates.GoodWins,
            EvilWins => Templates.EvilWins,
            Draw => Templates.Draw,
            Undecided => Templates.Undecided,
            _ => throw new ArgumentOutOfRangeException(nameof(ending), ending, "The ending rule has no such ending."),
        };
}

/// <summary>
/// The closing entries of the ending rule, each with the slot <c>{date}</c>. A scenario needs those its runs can reach
/// before a date end condition ends them (see <c>ScenarioFile</c>).
/// </summary>
/// <param name="GoodWins">The evil side's last stand has closed with no one, while the good side has someone left.</param>
/// <param name="EvilWins">The good side's last stand has closed with no one, while the evil side has someone left.</param>
/// <param name="Draw">A last stand has closed with no one, and the other side has no one left either.</param>
/// <param name="Undecided">No character has changed state for as long as the stall rule waits.</param>
public sealed record EndingTemplates(
    ChronicleTemplate? GoodWins = null,
    ChronicleTemplate? EvilWins = null,
    ChronicleTemplate? Draw = null,
    ChronicleTemplate? Undecided = null)
{
    public static EndingTemplates None { get; } = new();
}
