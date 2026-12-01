namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The tuning values for swaying (design §8, §16), scenario data like the battle values, so batch runs can settle them
/// without code changes. Each is in disposition points.
/// </summary>
public sealed record SwayRules
{
    /// <summary>The values of a scenario that sets none.</summary>
    public static SwayRules Default { get; } = new();

    /// <summary>
    /// How far a faction moves away from a side, each day, for each place it cares about (<see cref="Factions.Faction.Cares"/>)
    /// that the side harmed that day: had an army standing there at the end of the day, fought a battle there or captured
    /// it. Only a side the faction isn't on harms it. 0 or more; 0 makes harm move no one.
    /// </summary>
    public int HarmShift { get; init; } = 5;
}
