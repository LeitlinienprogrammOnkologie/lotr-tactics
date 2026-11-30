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
    private readonly FateRules _rules;
    private readonly List<FateInput> _inputs;
    private readonly List<PlacementRecord> _placements;
    private readonly HashSet<string> _rolled = new(StringComparer.Ordinal);
    private int _next;
    private int _nextPlacement;

    internal FateAccount(FateRules rules, IReadOnlyList<FateInput> inputs)
    {
        _rules = rules;
        _inputs = [.. inputs.OrderBy(i => i.Tick)];
        _placements = [.. _inputs.OfType<Placement>().Select(p => new PlacementRecord(p, rules.CostOf(p.Shift), PlacementState.Pending))];
    }

    /// <summary>The fate points the scenario gives Fate for the whole run.</summary>
    public decimal Budget => _rules.Budget;

    /// <summary>Every placement, in the order Fate makes them: by tick, then in the order they were given.</summary>
    public IReadOnlyList<PlacementRecord> Placements => _placements;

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
            if (!scenario.Anchors.Any(a => string.Equals(a.Id, input.Anchor, StringComparison.Ordinal)))
            {
                throw new FateException($"{Describe(input)}: '{input.Anchor}' is not one of the scenario's anchors.");
            }

            if (input.Tick < 0)
            {
                throw new FateException($"{Describe(input)}: a run's ticks start at 0.");
            }

            if (input is Placement { Shift: 0 or < -100 or > 100 })
            {
                throw new FateException($"{Describe(input)}: a placement shifts an anchor by 1 to 100 percentage points, up or down.");
            }
        }

        var account = new FateAccount(scenario.Fate, inputs);
        while (account._next < account._inputs.Count)
        {
            var input = account._inputs[account._next];
            decimal free = account.Free;
            if (account.MakeNext())
            {
                continue;
            }

            throw input switch
            {
                Placement placement when account.Budget == 0 => new FateException(
                    $"{Describe(placement)} costs {Points(account._rules.CostOf(placement.Shift))} fate points, but the scenario gives Fate no points."),
                Placement placement => new FateException(
                    $"{Describe(placement)} costs {Points(account._rules.CostOf(placement.Shift))} fate points, " +
                    $"but only {Points(free)} of the fate budget of {Points(account.Budget)} are free then."),
                _ => new FateException($"{Describe(input)} finds no placement standing on it."),
            };
        }
    }

    /// <summary>Makes every input whose tick has come by <paramref name="tick"/>.</summary>
    internal void MakeDue(int tick)
    {
        while (_next < _inputs.Count && _inputs[_next].Tick <= tick)
        {
            MakeNext();
        }
    }

    /// <summary>Makes the next input.</summary>
    /// <returns>False if it could not be made as given: a placement over the budget, or a withdrawal with nothing standing.</returns>
    private bool MakeNext()
    {
        switch (_inputs[_next++])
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

    private List<int> Standing(string anchor) =>
        [.. Enumerable.Range(0, _placements.Count).Where(i =>
            _placements[i].State == PlacementState.Standing && string.Equals(_placements[i].Placement.Anchor, anchor, StringComparison.Ordinal))];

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
