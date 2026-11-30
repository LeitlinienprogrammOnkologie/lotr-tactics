namespace LotrTactics.Core.Factions;

/// <summary>
/// A people or power (design §5). Its members share its beliefs (design §6). A character is in at most one faction,
/// and a character in none is factionless. <paramref name="Members"/> holds character ids.
/// </summary>
public sealed record Faction(string Id, string Name, IReadOnlyList<string> Members);
