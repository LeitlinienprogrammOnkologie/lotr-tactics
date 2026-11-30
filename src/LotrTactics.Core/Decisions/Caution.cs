namespace LotrTactics.Core.Decisions;

/// <summary>
/// How much a character weighs danger against their goals when choosing a way (design §7). Both kinds of danger are
/// weighed in travel days: how far the character would go out of their way to avoid them. A character with no caution
/// takes the quickest way, whatever lies on it.
/// </summary>
/// <param name="DangerWeight">The travel days that each point of a route's own danger counts for.</param>
/// <param name="HunterFactions">
/// The factions that hunt the character. Their characters are the hunters the character keeps away from, going only by
/// where the character's own faction believes they are (ADR-0002).
/// </param>
/// <param name="HunterWeight">The travel days that each hunter believed near a route counts for on that route.</param>
/// <param name="StaleAfter">
/// How many days old a sighting of a hunter can be and still be heeded. An older one is stale, and the character
/// ignores it.
/// </param>
public sealed record Caution(decimal DangerWeight, IReadOnlyList<string> HunterFactions, decimal HunterWeight, int StaleAfter)
{
    /// <summary>No caution at all: routes are weighed by their travel days alone.</summary>
    public static Caution None { get; } = new(0, [], 0, 0);
}

/// <summary>
/// A character's lean towards or away from <paramref name="Route"/>, which lets scenario data nudge runs towards
/// canonical choices without forcing them (design §4). The character counts the route's travel days times
/// <paramref name="Factor"/>: below 1 makes it more attractive, above 1 less. Danger is weighed on top, so it can
/// still turn the character away.
/// </summary>
public sealed record RoutePreference(string Route, decimal Factor);
