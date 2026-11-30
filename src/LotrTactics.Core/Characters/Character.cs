using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Characters;

/// <summary>A named individual, with the weighted goals they strive for (design §7) and their ratings (design §5).</summary>
public sealed record Character(string Id, string Name, IReadOnlyList<Goal> Goals, Ratings Ratings);

/// <summary>
/// Characters travelling together as one (design §5). Every character is in exactly one company, so a character
/// travelling alone is a company of one. <paramref name="Members"/> holds character ids.
/// </summary>
public sealed record Company(string Id, string Name, IReadOnlyList<string> Members, Position Position);
