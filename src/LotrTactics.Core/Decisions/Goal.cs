namespace LotrTactics.Core.Decisions;

/// <summary>
/// Something a character strives for, from the fixed generic vocabulary of design §7, with a weight from scenario
/// data that says how much it matters next to the character's other goals.
/// </summary>
public abstract record Goal(double Weight);

/// <summary>To be at <paramref name="Place"/>.</summary>
public sealed record ReachPlaceGoal(string Place, double Weight) : Goal(Weight);
