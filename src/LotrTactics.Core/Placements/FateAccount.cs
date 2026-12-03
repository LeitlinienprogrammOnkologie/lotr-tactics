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

    /// <summary>Withdrawn before its anchor rolled, so its points came back.</summary>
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
public sealed record PlacementRecord(Placement Placement, decimal Cost, PlacementState State, int? SettledOn = null);

/// <summary>
/// Fate's points in one run (design §3): the scenario's budget, and the placements Fate makes, tick by tick as the run
/// reaches them. A placement's points are committed while it stands. They are spent when its anchor rolls, refunded if it
/// is withdrawn first, and locked if the run ends before its anchor rolls.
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

    /// <summary>The points of placements withdrawn before their anchors rolled. Fate can place them again.</summary>
    public decimal Refunded => Sum(PlacementState.Refunded);

    /// <summary>The points of placements still standing when the run ended.</summary>
    public decimal Locked => Sum(PlacementState.Locked);

    /// <summary>The points Fate could still place: the budget less what is spent, standing or locked.</summary>
    public decimal Free => Budget - Spent - Sum(PlacementState.Standing) - Locked;

    /// <summary>
    /// Checks that Fate can make <paramref name="inputs"/> in <paramref name="scenario"/>: each placement is on one of its
    /// anchors, by 1 to 100 percentage points up or down, on a tick from 0, and within the fate budget on its tick; each
    /// withdrawal finds a placement standing. Which anchors roll when is only known as the run goes, so the budget is
    /// checked as if none ever rolls. Then every withdrawal is a refund, which is the most a run can free.
    /// </summary>
    /// <exception cref="FateException">An input cannot be made. The message says which and why.</exception>
    internal static void Check(Scenario scenario, IReadOnlyList<FateInput> inputs)
    {
        foreach (var input in inputs)
        {
            CheckOnItsOwn(scenario, input);
        }

        var account = new FateAccount(scenario, inputs);
        while (account._next < account._inputsByTick.Count)
        {
            var input = account._inputsByTick[account._next];
            decimal free = account.Free;
            if (!account.MakeNext())
            {
                throw account.CannotMake(input, free);
            }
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
    /// against the points free now, and a withdrawal against the placements standing now. A placement on an anchor that
    /// has already rolled is too late, and costs nothing.
    /// </summary>
    /// <exception cref="FateException">
    /// The input cannot be made, as for <see cref="Check"/>, or not now: a placement costs more than the points free, or
    /// a withdrawal finds no placement standing, because none was made or those made are spent. The account is unchanged.
    /// </exception>
    internal void MakeNow(FateInput input)
    {
        CheckOnItsOwn(_scenario, input);
        bool canMake = input switch
        {
            Placement p => _rules.CostOf(p.Shift) <= Free,
            _ => Standing(input.Anchor).Count > 0,
        };
        if (!canMake)
        {
            throw CannotMake(input, Free);
        }

        // A run started with its inputs replays it, so they must pass the check a start makes, which counts every
        // placement as standing until withdrawn: a placement given for a later tick keeps its claim on its points, and
        // one made too late counts as if it stood.
        try
        {
            Check(_scenario, [.. _inputsInOrderGiven, input]);
        }
        catch (FateException e)
        {
            throw new FateException($"{Describe(input)} cannot be taken, because Fate's inputs could not be replayed with it: {e.Message}", e);
        }

        _inputsInOrderGiven.Add(input);
        _inputsByTick.Insert(_next, input);
        if (input is Placement placement)
        {
            _placements.Insert(_nextPlacement, Pending(placement));
        }

        MakeNext();
    }

    /// <summary>Makes the next input.</summary>
    /// <returns>False if it could not be made as given: a placement over the budget, or a withdrawal with nothing standing.</returns>
    private bool MakeNext()
    {
        switch (_inputsByTick[_next++])
        {
            case Placement:
                var record = _placements[_nextPlacement];
                var state = _rolled.Contains(record.Placement.Anchor) ? PlacementState.TooLate
                    : record.Cost > Free ? PlacementState.OverBudget
                    : PlacementState.Standing;
                _placements[_nextPlacement++] = record with { State = state };
                return state != PlacementState.OverBudget;
            case Withdrawal withdrawal:
                var standing = Standing(withdrawal.Anchor);
                foreach (int i in standing)
                {
                    _placements[i] = _placements[i] with { State = PlacementState.Refunded, SettledOn = withdrawal.Tick };
                }

                return standing.Count > 0;
            default:
                throw new NotSupportedException("Fate cannot make this input yet.");
        }
    }

    /// <summary>The probability <paramref name="anchor"/> rolls at: its own, shifted by the placements standing on it.</summary>
    internal double ProbabilityOf(Anchor anchor)
    {
        int shift = Standing(anchor.Id).Sum(i => _placements[i].Placement.Shift);
        if (shift == 0)
        {
            return anchor.Probability;
        }

        // In decimal, so that 0.85 and 10 percentage points make 0.95 and not 0.9499999999999999.
        return (double)Math.Clamp((decimal)anchor.Probability + (shift / 100m), 0m, 1m);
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

    /// <summary>
    /// Checks what can be checked of <paramref name="input"/> without the inputs around it: it is on one of the
    /// scenario's anchors, on a tick from 0, and a placement shifts by 1 to 100 percentage points up or down. With the
    /// odds price, no placement can be made yet.
    /// </summary>
    private static void CheckOnItsOwn(Scenario scenario, FateInput input)
    {
        if (!scenario.Anchors.Any(a => string.Equals(a.Id, input.Anchor, StringComparison.Ordinal)))
        {
            throw new FateException($"{Describe(input)}: '{input.Anchor}' is not one of the scenario's anchors.");
        }

        if (input.Tick < 0)
        {
            throw new FateException($"{Describe(input)}: a run's ticks start at 0.");
        }

        // Until ticket 14 builds its rules, better no placement than one that shifts a probability by percentage points.
        if (input is Placement && scenario.Fate.Price is OddsPrice)
        {
            throw new FateException(
                $"Fate cannot place on '{input.Anchor}' on tick {input.Tick}: this version cannot place points by the odds, as the scenario prices them.");
        }

        if (input is Placement { Shift: 0 or < -100 or > 100 })
        {
            throw new FateException($"{Describe(input)}: a placement shifts an anchor by 1 to 100 percentage points, up or down.");
        }
    }

    /// <summary>Why <paramref name="input"/> cannot be made when <paramref name="free"/> points are free.</summary>
    private FateException CannotMake(FateInput input, decimal free) =>
        input switch
        {
            Placement placement when Budget == 0 => new FateException(
                $"{Describe(placement)} costs {Points(_rules.CostOf(placement.Shift))} fate points, but the scenario gives Fate no points."),
            Placement placement => new FateException(
                $"{Describe(placement)} costs {Points(_rules.CostOf(placement.Shift))} fate points, " +
                $"but only {Points(free)} of the fate budget of {Points(Budget)} are free then."),
            _ => new FateException($"{Describe(input)} finds no placement standing on it."),
        };

    private decimal Sum(PlacementState state) => _placements.Where(p => p.State == state).Sum(p => p.Cost);

    private static string Describe(FateInput input) =>
        input switch
        {
            Placement p => $"The placement of {p.Shift.ToString("+0;-0", CultureInfo.InvariantCulture)} percentage points on '{p.Anchor}' on tick {p.Tick}",
            _ => $"The withdrawal from '{input.Anchor}' on tick {input.Tick}",
        };

    /// <summary>Fate points as people read them: 4, 1.5 or 0.25, never 4.0.</summary>
    private static string Points(decimal points) => points.ToString("0.############", CultureInfo.InvariantCulture);
}
