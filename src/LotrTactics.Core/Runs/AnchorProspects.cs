using LotrTactics.Core.Anchors;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>When an anchor yet to roll can, as far as the scenario's dates and its other anchors say (<see cref="AnchorProspects"/>).</summary>
/// <param name="OpensIn">In how many days its dates first let it roll: 0 if they do today.</param>
/// <param name="Passed">Whether it can't roll any more.</param>
internal readonly record struct AnchorProspect(int OpensIn, bool Passed);

/// <summary>
/// When each anchor yet to roll can, seen from one day of a run, for the anchor panel to list near ones first (design §11).
/// Only what is sure is said: an anchor can't roll before its date windows open, nor before one it needs to have fired can.
/// It can't roll any more once a window has closed, one it needs to have fired missed or can't roll either, or one that must not
/// have fired did. Whatever else it waits for may still keep it from rolling.
/// </summary>
internal sealed class AnchorProspects
{
    private readonly Calendar _calendar;
    private readonly CalendarDate _today;
    private readonly Dictionary<string, Anchor> _anchors;
    private readonly Dictionary<string, AnchorRoll> _rolls;
    private readonly Dictionary<string, AnchorProspect> _known = new(StringComparer.Ordinal);

    public AnchorProspects(Scenario scenario, IReadOnlyList<AnchorRoll> rolls, CalendarDate today)
    {
        _calendar = scenario.Calendar;
        _today = today;
        _anchors = scenario.Anchors.ToDictionary(a => a.Id, StringComparer.Ordinal);
        _rolls = rolls.ToDictionary(r => r.Anchor, StringComparer.Ordinal);
    }

    /// <summary>The prospect of <paramref name="anchor"/>, which has not rolled yet.</summary>
    public AnchorProspect Of(Anchor anchor)
    {
        if (_known.TryGetValue(anchor.Id, out var known))
        {
            return known;
        }

        // One that needs itself to have fired, by way of others, never rolls, and this is what they find while it's worked out.
        _known.Add(anchor.Id, new AnchorProspect(OpensIn: 0, Passed: true));
        int opensIn = 0;
        bool passed = false;
        foreach (var precondition in anchor.Preconditions)
        {
            var needs = OfNeeding(precondition);
            opensIn = Math.Max(opensIn, needs.OpensIn);
            passed |= needs.Passed;
        }

        return _known[anchor.Id] = new AnchorProspect(opensIn, passed);
    }

    /// <summary>The prospect of an anchor that needs nothing but <paramref name="precondition"/>.</summary>
    private AnchorProspect OfNeeding(AnchorPrecondition precondition) =>
        precondition switch
        {
            DateWindow window => new AnchorProspect(
                window.From is { } from ? Math.Max(0, _calendar.DaysBetween(_today, from)) : 0,
                window.To is { } to && to < _today),
            AnchorFired needed when _rolls.TryGetValue(needed.Anchor, out var roll) => new AnchorProspect(OpensIn: 0, Passed: !roll.Fired),
            AnchorFired needed => Of(_anchors[needed.Anchor]),
            AnchorNotFired barring => new AnchorProspect(OpensIn: 0, _rolls.TryGetValue(barring.Anchor, out var roll) && roll.Fired),
            _ => new AnchorProspect(OpensIn: 0, Passed: false),
        };
}
