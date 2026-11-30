namespace LotrTactics.Core.Decisions;

/// <summary>
/// Something a character strives for, from the fixed generic vocabulary of design §7, with a weight from scenario
/// data that says how much it matters next to the character's other goals.
/// </summary>
public abstract record Goal(double Weight);

/// <summary>To be at <paramref name="Place"/>.</summary>
public sealed record ReachPlaceGoal(string Place, double Weight) : Goal(Weight);

/// <summary>
/// To find the character <paramref name="Character"/>, going only by what the hunter's faction believes about where
/// they are (design §6, §7, ADR-0002).
/// </summary>
/// <param name="StaleAfter">
/// How many days old a sighting can be and still be ridden for. An older one is stale, and the hunter searches around it.
/// </param>
/// <param name="SearchWidening">
/// How many travel days the search around a stale sighting reaches further out for each day it has been stale.
/// </param>
public sealed record HuntGoal(string Character, int StaleAfter, double SearchWidening, double Weight) : Goal(Weight);
