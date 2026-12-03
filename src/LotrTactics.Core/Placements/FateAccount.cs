using System.Globalization;
using LotrTactics.Core.Anchors;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Placements;

/// <summary>Where a placement stands in a run.</summary>
public enum PlacementState
{
    /// <summary>Its tick has not come yet.</summary>
    Pending,

    /// <summary>Made, with its points committed, and its anchor has not rolled yet.</summary>
    Standing,

    /// <summary>Its anchor rolled while it stood, at the shifted probability, so its points are gone.</summary>
    Spent,

    /// <summary>Withdrawn before its anchor rolled, so its points came back, less those that lost (<see cref="PlacementRecord.Lost"/>).</summary>
    Refunded,

    /// <summary>Still standing when the run ended, because its anchor never rolled, so its points stay locked.</summary>
    Locked,

    /// <summary>Its anchor had already rolled, or the run had ended, by its tick, so it had no effect and cost nothing.</summary>
    TooLate,

    /// <summary>
    /// Fate did not have the points on its tick, because a withdrawal it counted on came after that anchor had rolled, so
    /// it had no effect and cost nothing.
    /// </summary>
    OverBudget,
}

/// <summary>One of Fate's placements in a run: what it <paramref name="Cost"/> or would cost, and where it stands.</summary>
/// <param name="SettledOn">The tick it was spent or refunded on, or null if it was neither.</param>
/// <param name="Lost">
/// How much of its cost didn't come back when it was withdrawn: its part of what the withdrawal lost, which the scenario's
/// price works out over all the placements taken back (design §3). 0 for a placement that wasn't withdrawn.
/// </param>
public sealed record PlacementRecord(Placement Placement, decimal Cost, PlacementState State, int? SettledOn = null, decimal Lost = 0);

/// <summary>
/// Fate's points in one run (design §3): the scenario's budget, and the placements Fate makes, tick by tick as the run
/// reaches them. A placement's points are committed while it stands. They are spent when its anchor rolls, refunded if it
/// is withdrawn first, less those the scenario's price takes for that, and locked if the run ends before its anchor rolls.
/// </summary>
public sealed class FateAccount
{
    private readonly Scenario _scenario;
    private readonly FateRules _rules;
    /// <summary>The inputs in the order Fate gave them: those the run started with, then those made live.</summary>
    private readonly List<FateInput> _inputsInOrderGiven;

    /// <summary>The same inputs in the order they are made: by tick, then in the order they were given.</summary>
    private readonly List<FateInput> _inputsByTick;

    private readonly List<PlacementRecord> _placements;
    private readonly HashSet<string> _rolled = new(StringComparer.Ordinal);
    private int _next;
    private int _nextPlacement;

    internal FateAccount(Scenario scenario, IReadOnlyList<FateInput> inputs)
    {
        _scenario = scenario;
        _rules = scenario.Fate;
        _inputsInOrderGiven = [.. inputs];
        _inputsByTick = [.. inputs.OrderBy(i => i.Tick)];
        _placements = [.. _inputsByTick.OfType<Placement>().Select(Pending)];
    }

    /// <summary>Every input Fate has given: those the run started with, as given, then those made live, in the order they were made.</summary>
    internal IReadOnlyList<FateInput> Inputs => _inputsInOrderGiven;

    /// <summary>The fate points the scenario gives Fate for the whole run.</summary>
    public decimal Budget => _rules.Budget;

    /// <summary>Every placement, in the order Fate makes them: by tick, then in the order they were given.</summary>
    public IReadOnlyList<PlacementRecord> Placements => _placements;

    /// <summary>The placements on <paramref name="anchor"/>, in the order Fate makes them.</summary>
    public IEnumerable<PlacementRecord> PlacementsOn(string anchor) =>
        _placements.Where(p => string.Equals(p.Placement.Anchor, anchor, StringComparison.Ordinal));

    /// <summary>The points of placements whose anchors rolled while they stood.</summary>
    public decimal Spent => Sum(PlacementState.Spent);

    /// <summary>The points that came back from placements withdrawn before their anchors rolled. Fate can place them again.</summary>
    public decimal Refunded => Sum(PlacementState.Refunded) - Lost;

    /// <summary>
    /// The points withdrawals lost, because they took back placements made on an earlier day. Fate can't place them again.
    /// Always 0 with a <see cref="PercentagePrice"/>.
    /// </summary>
    public decimal Lost => _placements.Sum(p => p.Lost);

    /// <summary>The points of placements still standing when the run ended.</summary>
    public decimal Locked => Sum(PlacementState.Locked);

    /// <summary>The points Fate could still place: the budget less what is spent, lost, standing or locked.</summary>
    public decimal Free => Budget - Spent - Lost - Sum(PlacementState.Standing) - Locked;

    /// <summary>
    /// Checks that Fate can make <paramref name="inputs"/> in <paramref name="scenario"/>: each placement is on one of its
    /// anchors, as the scenario's price allows there and beside what stands, on a tick from 0, and within the fate budget
    /// on its tick; each withdrawal finds a placement standing. Which anchors roll when is only known as the run goes, so
    /// this is checked as if none ever rolls. Then every placement stands until it is withdrawn, even one the run will find
    /// too late, and every withdrawal returns what the price gives back. That is the most a run can free of the placements
    /// made in time, and no more ever stands on an anchor yet to roll than is counted here.
    /// </summary>
    /// <exception cref="FateException">An input cannot be made. The message says which and why.</exception>
    internal static void Check(Scenario scenario, IReadOnlyList<FateInput> inputs)
    {
        foreach (var input in inputs)
        {
            CheckOnItsOwn(scenario, input);
        }

        var account = new FateAccount(scenario, inputs);
        foreach (var input in account._inputsByTick)
        {
            account.CheckAsItStands(input);
            account.MakeNext();
        }
    }

    /// <summary>Makes every input whose tick has come by <paramref name="tick"/>.</summary>
    internal void MakeDue(int tick)
    {
        while (_next < _inputsByTick.Count && _inputsByTick[_next].Tick <= tick)
        {
            MakeNext();
        }
    }

    /// <summary>
    /// Makes <paramref name="input"/> at once, on its tick, which is the run's current one: after every input made by
    /// then, and before any given for a later tick. It is checked against the account as it stands now: a placement
    /// against the points free now and what stands beside it, and a withdrawal against the placements standing now. A
    /// placement on an anchor that has already rolled is too late, and costs nothing.
    /// </summary>
    /// <exception cref="FateException">
    /// The input cannot be made, as for <see cref="Check"/>, or not now: a placement costs more than the points free, the
    /// scenario's price doesn't allow it beside those standing, or a withdrawal finds no placement standing, because none
    /// was made or those made are spent. The account is unchanged.
    /// </exception>
    internal void MakeNow(FateInput input)
    {
        CheckOnItsOwn(_scenario, input);
        CheckAsItStands(input);

        // A run started with its inputs replays it, so they must pass the check a start makes, which counts every
        // placement as standing until withdrawn: a placement given for a later tick keeps its claim on its points, and
        // one made too late counts as if it stood.
        try
        {
            Check(_scenario, [.. _inputsInOrderGiven, input]);
        }
        catch (FateException e)
        {
            throw new FateException($"{Describe(input, _rules)} cannot be taken, because Fate's inputs could not be replayed with it: {e.Message}", e);
        }

        _inputsInOrderGiven.Add(input);
        _inputsByTick.Insert(_next, input);
        if (input is Placement placement)
        {
            _placements.Insert(_nextPlacement, Pending(placement));
        }

        MakeNext();
    }

    /// <summary>
    /// Makes the next input, which has passed <see cref="Check"/>. All a run can still lack for a placement on an anchor yet
    /// to roll is its points, because an anchor rolled before a withdrawal could free them. What the price allows there it
    /// has, since no more stands on it than <see cref="Check"/> counted. A withdrawal may find nothing left standing.
    /// </summary>
    private void MakeNext()
    {
        switch (_inputsByTick[_next++])
        {
            case Placement:
                var record = _placements[_nextPlacement];
                var state = _rolled.Contains(record.Placement.Anchor) ? PlacementState.TooLate
                    : record.Cost > Free ? PlacementState.OverBudget
                    : PlacementState.Standing;
                _placements[_nextPlacement++] = record with { State = state };
                break;
            case Withdrawal withdrawal:
                var lostOfEach = _rules.Price.LostByWithdrawing(StandingOn(withdrawal.Anchor), withdrawal.Tick);
                foreach (var (i, lost) in Standing(withdrawal.Anchor).Zip(lostOfEach))
                {
                    _placements[i] = _placements[i] with { State = PlacementState.Refunded, SettledOn = withdrawal.Tick, Lost = lost };
                }

                break;
            default:
                throw new NotSupportedException("Fate cannot make this input yet.");
        }
    }

    /// <summary>
    /// The probability <paramref name="anchor"/> rolls at on <paramref name="tick"/>: its own, moved by the placements
    /// standing on it as the scenario's price says.
    /// </summary>
    internal double ProbabilityOf(Anchor anchor, int tick) => _rules.Price.ProbabilityOf(anchor, StandingOn(anchor.Id), tick);

    /// <summary>
    /// The probability <paramref name="anchor"/> would roll at once every placement standing on it now counts as early, or
    /// null where the scenario's price has no such bonus.
    /// </summary>
    internal double? EarlyProbabilityOf(Anchor anchor) => _rules.Price.EarlyProbabilityOf(anchor, StandingOn(anchor.Id));

    /// <summary>
    /// What a withdrawal from <paramref name="anchor"/> on <paramref name="tick"/> would return of the points standing there now,
    /// and what it would lose, or null if none stand there.
    /// </summary>
    internal (decimal Returns, decimal Loses)? WithdrawalFrom(string anchor, int tick)
    {
        var standing = StandingOn(anchor);
        if (standing.Count == 0)
        {
            return null;
        }

        decimal lost = _rules.Price.LostByWithdrawing(standing, tick).Sum();
        return (standing.Sum(p => _rules.CostOf(p.Shift)) - lost, lost);
    }

    /// <summary>Spends the placements standing on <paramref name="anchor"/>, which has just rolled on <paramref name="tick"/>.</summary>
    internal void Rolled(string anchor, int tick)
    {
        _rolled.Add(anchor);
        foreach (int i in Standing(anchor))
        {
            _placements[i] = _placements[i] with { State = PlacementState.Spent, SettledOn = tick };
        }
    }

    /// <summary>Settles the account at the end of the run: standing placements are locked, and pending ones too late.</summary>
    internal void Close()
    {
        for (int i = 0; i < _placements.Count; i++)
        {
            _placements[i] = _placements[i].State switch
            {
                PlacementState.Standing => _placements[i] with { State = PlacementState.Locked },
                PlacementState.Pending => _placements[i] with { State = PlacementState.TooLate },
                _ => _placements[i],
            };
        }
    }

    /// <summary>A record of <paramref name="placement"/> before its tick comes, at what it would cost.</summary>
    private PlacementRecord Pending(Placement placement) => new(placement, _rules.CostOf(placement.Shift), PlacementState.Pending);

    private List<int> Standing(string anchor) =>
        [.. Enumerable.Range(0, _placements.Count).Where(i =>
            _placements[i].State == PlacementState.Standing && string.Equals(_placements[i].Placement.Anchor, anchor, StringComparison.Ordinal))];

    private List<Placement> StandingOn(string anchor) => [.. Standing(anchor).Select(i => _placements[i].Placement)];

    /// <summary>
    /// Checks what can be checked of <paramref name="input"/> without the inputs around it: it is on one of the
    /// scenario's anchors, on a tick from 0, and the scenario's price allows a placement like it there.
    /// </summary>
    private static void CheckOnItsOwn(Scenario scenario, FateInput input)
    {
        string described = Describe(input, scenario.Fate);
        var anchor = scenario.Anchors.FirstOrDefault(a => string.Equals(a.Id, input.Anchor, StringComparison.Ordinal))
            ?? throw new FateException($"{described}: '{input.Anchor}' is not one of the scenario's anchors.");

        if (input.Tick < 0)
        {
            throw new FateException($"{described}: a run's ticks start at 0.");
        }

        if (input is Placement placement && scenario.Fate.Price.WhyNever(anchor, placement.Shift) is { } reason)
        {
            throw new FateException($"{described}: {reason}");
        }
    }

    /// <summary>Checks that <paramref name="input"/>, which is right on its own, can be made with the account as it stands.</summary>
    private void CheckAsItStands(FateInput input)
    {
        var standing = StandingOn(input.Anchor);
        string? reason = input switch
        {
            Placement placement => _rules.Price.WhyNotBeside(standing, placement.Shift) ?? WhyNotAffordable(_rules.CostOf(placement.Shift)),
            _ => standing.Count > 0 ? null : "finds no placement standing on it.",
        };
        if (reason is not null)
        {
            throw new FateException($"{Describe(input, _rules)} {reason}");
        }
    }

    private string? WhyNotAffordable(decimal cost) =>
        cost <= Free ? null
        : Budget == 0 ? $"costs {Points(cost)} fate points, but the scenario gives Fate no points."
        : $"costs {Points(cost)} fate points, but only {Points(Free)} of the fate budget of {Points(Budget)} are free then.";

    private decimal Sum(PlacementState state) => _placements.Where(p => p.State == state).Sum(p => p.Cost);

    private static string Describe(FateInput input, FateRules rules) =>
        input switch
        {
            Placement p => $"The placement of {rules.Price.Describe(p.Shift)} on '{p.Anchor}' on tick {p.Tick}",
            _ => $"The withdrawal from '{input.Anchor}' on tick {input.Tick}",
        };

    /// <summary>Fate points as people read them: 4, 1.5 or 0.25, never 4.0.</summary>
    private static string Points(decimal points) => points.ToString("0.############", CultureInfo.InvariantCulture);
}
