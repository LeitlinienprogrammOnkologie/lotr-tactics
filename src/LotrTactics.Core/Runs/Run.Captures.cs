using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Runs;

/// <summary>A run's places changing owner (design §5, §9), and the chronicle entries for it.</summary>
public sealed partial class Run
{
    private readonly List<Capture> _captures = [];

    /// <summary>Every place that changed owner so far, in the order it happened.</summary>
    public IReadOnlyList<Capture> Captures => _captures;

    /// <summary>
    /// Gives every place an army takes at the end of the tick to that army's faction (<see cref="Runs.Captures"/>), and
    /// writes it, known to the old and new owners.
    /// </summary>
    private void SettleCaptures()
    {
        foreach (var capture in Runs.Captures.OneTick(_armies, _owners, Scenario, Tick))
        {
            _captures.Add(capture);
            List<string> owners = capture.From is { } from ? [from, capture.To] : [capture.To];
            Write(
                Scenario.Templates.PlaceCaptured!,
                Scenario.InFactionOrder(owners),
                (ChronicleSlots.Army, _armies.First(a => string.Equals(a.Id, capture.Army, StringComparison.Ordinal)).Name),
                (ChronicleSlots.Place, Scenario.Map.Place(capture.Place).Name),
                (ChronicleSlots.Faction, Scenario.Factions.First(f => string.Equals(f.Id, capture.To, StringComparison.Ordinal)).Name));
        }
    }
}
