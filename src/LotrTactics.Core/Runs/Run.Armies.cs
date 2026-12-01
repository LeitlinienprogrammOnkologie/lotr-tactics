using LotrTactics.Core.Armies;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Decisions;

namespace LotrTactics.Core.Runs;

/// <summary>A run's armies (design §5, §9): how they march, and the chronicle entries for it.</summary>
public sealed partial class Run
{
    /// <summary>
    /// Marches every army through the tick in the order they stand, each deciding on what its faction believed at the
    /// start of the day (<paramref name="decisions"/>).
    /// </summary>
    /// <returns>What the armies did, in order.</returns>
    private List<ArmyMovement> MarchArmies(DecisionContext decisions)
    {
        var movements = new List<ArmyMovement>();
        for (int i = 0; i < _armies.Count; i++)
        {
            _armies[i] = March.OneTick(_armies[i], decisions, movements);
        }

        return movements;
    }

    /// <summary>Writes an army's departure or arrival, known to the army's own faction.</summary>
    private void Write(ArmyMovement movement)
    {
        List<string> knownTo = [movement.Army.Faction];
        var map = Scenario.Map;
        switch (movement)
        {
            case ArmyDeparture departure:
                Write(
                    Scenario.Templates.ArmyDeparture!,
                    knownTo,
                    (ChronicleSlots.Army, departure.Army.Name),
                    (ChronicleSlots.From, map.Place(departure.From).Name),
                    (ChronicleSlots.To, map.Place(departure.To).Name));
                break;
            case ArmyArrival arrival:
                Write(
                    Scenario.Templates.ArmyArrival!,
                    knownTo,
                    (ChronicleSlots.Army, arrival.Army.Name),
                    (ChronicleSlots.Place, map.Place(arrival.Place).Name));
                break;
            default:
                throw new NotSupportedException($"A {movement.GetType().Name} has no chronicle entry yet.");
        }
    }
}
