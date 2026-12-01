namespace LotrTactics.Core.Factions;

/// <summary>
/// On <paramref name="Tick"/>, <paramref name="Faction"/> went from <paramref name="From"/> to <paramref name="To"/>, its
/// disposition having reached a side or come back inside ±30 (design §5). Plain data (ADR-0004).
/// </summary>
/// <param name="Faction">The id of the faction.</param>
public sealed record SideChange(int Tick, string Faction, Side From, Side To);
