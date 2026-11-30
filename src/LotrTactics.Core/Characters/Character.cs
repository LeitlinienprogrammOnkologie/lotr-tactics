using LotrTactics.Core.Decisions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Characters;

/// <summary>A named individual, with the weighted goals they strive for (design §7) and their ratings (design §5).</summary>
public sealed record Character(string Id, string Name, IReadOnlyList<Goal> Goals, Ratings Ratings)
{
    /// <summary>How much the character weighs danger against their goals when choosing a way.</summary>
    public Caution Caution { get; init; } = Caution.None;

    /// <summary>The routes the character leans towards or away from, each listed once.</summary>
    public IReadOnlyList<RoutePreference> RoutePreferences { get; init; } = [];
}

/// <summary>
/// Characters travelling together as one (design §5). Every character is in exactly one company, so a character
/// travelling alone is a company of one. <paramref name="Members"/> holds character ids.
/// </summary>
public sealed record Company(string Id, string Name, IReadOnlyList<string> Members, Position Position);
