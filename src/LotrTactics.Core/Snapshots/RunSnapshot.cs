using System.Text.Json.Serialization;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Placements;

namespace LotrTactics.Core.Snapshots;

/// <summary>
/// What a run looks like at one moment, as plain data for a viewer (design §11, ADR-0004): the time controls' tick and
/// date, how the run ended, and the tokens on the map. It holds ids for places, routes, characters, factions and
/// anchors, never references into the run, so it serialises to JSON (<see cref="RunJson"/>) and stays as it was however
/// the run goes on.
/// </summary>
/// <param name="Tick">The run's current tick (<see cref="Runs.Run.Tick"/>).</param>
/// <param name="Date">The date of <paramref name="Tick"/>, as the scenario's calendar writes it in the chronicle.</param>
/// <param name="EndedBy">How the run ended (<see cref="Runs.Run.EndedBy"/>), or null while it is still going.</param>
/// <param name="Companies">The companies, in the run's order (<see cref="Runs.Run.Companies"/>).</param>
/// <param name="Armies">The armies in the run, in the run's order (<see cref="Runs.Run.Armies"/>).</param>
/// <param name="Places">Every place on the scenario's map, in the map's order.</param>
/// <param name="Sides">The scenario's sides, in the order it declares them.</param>
/// <param name="Hostility">
/// The pairs of sides hostile to each other now, each as the ids of its two sides: those the scenario declares, in its
/// order, as anchors have left them, then those anchors have made hostile, in the order they did (<see cref="Runs.Run.Hostility"/>).
/// </param>
/// <param name="Factions">Every faction in the scenario, in the scenario's order.</param>
/// <param name="Characters">Every character in the scenario, in the scenario's order.</param>
/// <param name="Anchors">The anchor panel: every anchor in the scenario, in the scenario's order.</param>
/// <param name="Fate">Fate's points (<see cref="Runs.Run.Fate"/>).</param>
/// <param name="Incidents">The run's incident state (design §4.1).</param>
public sealed record RunSnapshot(
    int Tick,
    string Date,
    string? EndedBy,
    IReadOnlyList<CompanySnapshot> Companies,
    IReadOnlyList<ArmySnapshot> Armies,
    IReadOnlyList<PlaceSnapshot> Places,
    IReadOnlyList<SideSnapshot> Sides,
    IReadOnlyList<IReadOnlyList<string>> Hostility,
    IReadOnlyList<FactionSnapshot> Factions,
    IReadOnlyList<CharacterSnapshot> Characters,
    IReadOnlyList<AnchorSnapshot> Anchors,
    FateSnapshot Fate,
    IncidentsSnapshot Incidents)
{
    /// <summary>
    /// The run's verdict (<see cref="Runs.Run.Verdict"/>), or null while it has none. The JSON has no verdict then, so that
    /// of a scenario without verdict conditions is as it was before there were any.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public VerdictSnapshot? Verdict { get; init; }

    /// <summary>
    /// How many days the run has been played on past its ending (<see cref="Runs.Run.DaysPlayedOn"/>). The JSON leaves it out
    /// while it is 0, so that of a run no one has played on is as it was before anyone could.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int DaysPlayedOn { get; init; }
}

/// <summary>
/// A run's verdict: the id of the verdict condition or the ending that decided the war, the id of the side it was decided
/// for, and the tick (<see cref="Verdicts.Verdict"/>).
/// </summary>
public sealed record VerdictSnapshot(string Id, string Side, int Tick);

/// <summary>A company, its members' character ids, and where it stands.</summary>
public sealed record CompanySnapshot(string Id, string Name, IReadOnlyList<string> Members, PositionSnapshot Position);

/// <summary>An army: the id of its faction, its strength and morale, the id of its army leader if it has one, and where it stands.</summary>
public sealed record ArmySnapshot(
    string Id, string Name, string Faction, int Strength, double Morale, string? Leader, PositionSnapshot Position);

/// <summary>Where a company or an army stands: at a place, or on a route and how far along it.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(AtPlaceSnapshot), "atPlace")]
[JsonDerivedType(typeof(OnRouteSnapshot), "onRoute")]
public abstract record PositionSnapshot;

/// <summary>At the place <paramref name="Place"/>.</summary>
public sealed record AtPlaceSnapshot(string Place) : PositionSnapshot;

/// <summary>
/// On the route <paramref name="Route"/>, from the place <paramref name="From"/> to the place <paramref name="To"/>,
/// <paramref name="DaysTravelled"/> days along of the <paramref name="RouteDays"/> it takes: the route's travel days for
/// a company, and those times its march pace for an army. A company marching with an army counts in travel days too.
/// </summary>
public sealed record OnRouteSnapshot(string Route, string From, string To, decimal DaysTravelled, decimal RouteDays) : PositionSnapshot;

/// <summary>
/// A place on the map, the id of the faction that owns it, or null if no one does, and how strongly it is built for
/// defence: 0 for an open place (<see cref="Runs.Run.FortificationsOf"/>).
/// </summary>
public sealed record PlaceSnapshot(string Id, string? Owner, int Fortifications);

/// <summary>One of the sides the scenario declares (design §5): the id scenario data names it by, and the name reports print.</summary>
public sealed record SideSnapshot(string Id, string Name);

/// <summary>
/// A faction, the id of the side it is on now, or "neutral", its dispositions now toward each of the scenario's sides, in
/// declaration order (<see cref="Runs.Run.DispositionsOf"/>), and the id of its leader now (<see cref="Runs.Run.LeaderOf"/>),
/// or null if it has none. No one number stands for its leaning, since one stands for two dispositions only where two
/// sides are hostile to each other (design §5).
/// </summary>
public sealed record FactionSnapshot(
    string Id, string Name, string Side, IReadOnlyList<DispositionSnapshot> Dispositions, string? Leader);

/// <summary>A disposition toward the side with the id <paramref name="Side"/>, from -100 to +100.</summary>
public sealed record DispositionSnapshot(string Side, int Disposition);

/// <summary>
/// A character, the id of the faction they are in now, or null if they are in none, the id of the side they are on now,
/// or "neutral" (<see cref="Runs.Run.SideOf"/>), their state, the id of the character who dominates them
/// (<see cref="Runs.Run.DominatorOf"/>), or null if no one does, their will and hope, their ratings, and the names of the
/// items they hold now, in the scenario's order. A character who has switched side is in the first faction on the side
/// they switched to (design §5), and one in no faction is on a side of their own, so the side is told apart from the
/// faction. A dominated character is subdued.
/// </summary>
public sealed record CharacterSnapshot(
    string Id,
    string Name,
    string? Faction,
    string Side,
    CharacterState State,
    string? DominatedBy,
    double Will,
    double Hope,
    RatingsSnapshot Ratings,
    IReadOnlyList<string> Items);

/// <summary>A character's ratings (design §5), each from 1 to 10.</summary>
public sealed record RatingsSnapshot(int Prowess, int Stealth, int Perception, int Leadership, int Persuasion);

/// <summary>An anchor as the anchor panel shows it.</summary>
/// <param name="RolledOn">The tick it rolled on, or null if it has not rolled yet.</param>
/// <param name="Fired">Whether it fired when it rolled: false until it has.</param>
/// <param name="Probability">
/// The probability it would roll at now, from 0 to 1: its own, moved by Fate's placements standing on it. Once it has
/// rolled, the probability it rolled at.
/// </param>
/// <param name="Placements">Fate's placements on it, in the order Fate makes them, whatever became of them.</param>
/// <remarks>The JSON leaves out what isn't so or isn't there, such as the source of an anchor that gives none.</remarks>
public sealed record AnchorSnapshot(
    string Id, string Name, int? RolledOn, bool Fired, double Probability, IReadOnlyList<PlacementSnapshot> Placements)
{
    /// <summary>
    /// Whether the story swings on it (<see cref="Anchors.Anchor.Hinge"/>): with the odds price, the only kind Fate can place
    /// points on.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Hinge { get; init; }

    /// <summary>Where the event comes from, in the scenario's own words, or null if it doesn't say.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Source { get; init; }

    /// <summary>The name of the arc it belongs to, or null for one in the scenario file itself.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Arc { get; init; }

    /// <summary>The id of the anchor it follows from, which the panel shows it under, or null.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Follows { get; init; }

    /// <summary>
    /// With the odds price, the probability a hinge yet to roll would roll at once the early bonus counts for every point that
    /// stands on it now, if Fate leaves them there (design §3). That's <see cref="Probability"/> itself if it counts for all of
    /// them already, or if none stands there. Null for any other anchor, with percentage points, and once it has rolled.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? EarlyProbability { get; init; }

    /// <summary>What withdrawing from it on the run's tick would do, with either price, or null if no placement stands on it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WithdrawalSnapshot? Withdrawal { get; init; }

    /// <summary>
    /// The first tick the scenario's dates let it roll on, while that is still to come, or null: that of its own date windows,
    /// and no sooner than that of any anchor it needs to have fired. What else it waits for, such as someone coming to a
    /// place, may be days away even then.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Opens { get; init; }

    /// <summary>
    /// Whether it has not rolled and never will: a date window of its own has closed, an anchor it needs to have fired missed
    /// or has passed itself, or one that must not have fired did.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Passed { get; init; }
}

/// <summary>
/// What a withdrawal would return of the points standing on an anchor, and what it would lose, which is always 0 with
/// percentage points (design §3).
/// </summary>
public sealed record WithdrawalSnapshot(decimal Returns, decimal Loses);

/// <summary>
/// One of Fate's placements on an anchor (<see cref="Placements.PlacementRecord"/>): the percentage points or, with the odds
/// price, the points it moves the anchor by, the tick it is made on, what it costs, and where it stands.
/// </summary>
/// <param name="SettledOn">The tick it was spent or refunded on, or null if it was neither.</param>
public sealed record PlacementSnapshot(int Shift, int Tick, decimal Cost, PlacementState State, int? SettledOn)
{
    /// <summary>
    /// How much of its cost withdrawing it lost (<see cref="Placements.PlacementRecord.Lost"/>). The JSON leaves out a 0, as it
    /// always is with percentage points.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public decimal Lost { get; init; }
}

/// <summary>Fate's points (<see cref="Placements.FateAccount"/>): the budget, and how much of it is free, spent, refunded and locked.</summary>
public sealed record FateSnapshot(decimal Budget, decimal Free, decimal Spent, decimal Refunded, decimal Locked)
{
    /// <summary>The points withdrawals lost. The JSON leaves out a 0, as it always is with percentage points.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public decimal Lost { get; init; }

    /// <summary>
    /// The odds price, or null where a placement shifts any anchor by percentage points instead. The JSON leaves it out then, so
    /// a viewer tells which price applies by whether it's there.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OddsSnapshot? Odds { get; init; }
}

/// <summary>
/// The scenario's <see cref="Placements.OddsPrice"/>: what a point multiplies or divides a hinge's odds by, the most points that
/// can stand on one hinge, the days after which a placement counts as early, and how many times it counts then, and the share
/// of the points placed before its day that a withdrawal returns, rounded down over all of them together.
/// </summary>
public sealed record OddsSnapshot(double PerPoint, int Limit, int EarlyDays, double EarlyFactor, decimal WithdrawalReturns);

/// <summary>
/// The run's incident state (design §4.1): what decides which incidents can still happen.
/// </summary>
/// <param name="Spent">The ids of the place incidents that have happened, and so never happen again in the run, in the scenario's order.</param>
/// <param name="Cooldowns">Every common incident that has happened, in the scenario's order, with the tick it last happened on.</param>
/// <param name="CommonsMet">
/// Every common incident each company or army has met, and so never meets again, in the order they happened.
/// </param>
/// <param name="Delays">
/// The part of the next day's travel or march each company or army has lost to incidents today, in the ordinal order of
/// their ids. Empty between days on which no incident delayed anyone.
/// </param>
public sealed record IncidentsSnapshot(
    IReadOnlyList<string> Spent, IReadOnlyList<CooldownSnapshot> Cooldowns, IReadOnlyList<CommonMetSnapshot> CommonsMet, IReadOnlyList<DelaySnapshot> Delays);

/// <summary>
/// A common incident that has happened, and the tick it last happened on. It rests, for everyone, until the scenario's
/// cooldown has passed since then.
/// </summary>
public sealed record CooldownSnapshot(string Incident, int LastMet);

/// <summary>The company or army <paramref name="Subject"/> has met the common incident <paramref name="Incident"/>, and never meets it again.</summary>
public sealed record CommonMetSnapshot(string Incident, string Subject);

/// <summary>The company or army <paramref name="Subject"/> will travel or march <paramref name="Days"/> less on the next day, from 0 to 1.</summary>
public sealed record DelaySnapshot(string Subject, decimal Days);
