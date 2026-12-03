namespace LotrTactics.Core.Factions;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="First"/> and <paramref name="Second"/> became hostile to each other, or
/// made peace (spec "Sides and hostility"), as an anchor's effect named them, in that order. Plain data (ADR-0004).
/// </summary>
/// <param name="Hostile">Whether they became hostile; false if they made peace.</param>
public sealed record HostilityChange(int Tick, Side First, Side Second, bool Hostile);
