namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Main factions (design §5, spec "Main factions, regions and edge places"): who is in which faction. Each character may
/// name theirs, the one that decides their side and what they believe:
/// <code>
/// "characters": [ { ..., "faction": "faction-id" } ]   // optional: a character who names none is factionless
/// </code>
/// A faction's members are then the characters who name it, in the scenario's order of characters. Or each faction lists its
/// own members, as the slices' do, and they keep that order:
/// <code>
/// "factions": [ { ..., "members": [ "character-id", ... ] } ]   // may be empty; a character is in one faction at most
/// </code>
/// A scenario does one or the other throughout, its listed files included. Everything else reads the members the same
/// either way.
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>
    /// Checks that the scenario says who is in which faction in one way throughout, and that every faction a character names
    /// is one of the scenario's.
    /// </summary>
    private static void CheckMainFactions(ScenarioList<FactionData> factions, ScenarioList<CharacterData> characters)
    {
        int naming = characters.FindIndex(c => c.Faction is not null);
        int listing = factions.FindIndex(f => f.Members is not null);
        if (naming >= 0 && listing >= 0)
        {
            throw new FormatException(
                $"{characters.WhereIs(naming)}.faction is given, and so is {factions.WhereIs(listing)}.members, but a scenario uses one or the other throughout.");
        }

        int without = factions.FindIndex(f => f.Members is null);
        if (listing >= 0 && without >= 0)
        {
            throw new FormatException($"{factions.WhereIs(without)}.members is needed, because {factions.WhereIs(listing)} has its own.");
        }

        List<string> ids = [.. factions.Select(f => f.Id)];
        for (int i = 0; i < characters.Count; i++)
        {
            if (characters[i].Faction is { } faction)
            {
                _ = FactionIn(ids, faction, $"{characters.WhereIs(i)}.faction");
            }
        }
    }

    /// <summary>The ids of the characters who name <paramref name="faction"/>, in the scenario's order of characters.</summary>
    private static List<string> CharactersNaming(string faction, List<CharacterData> characters) =>
        [.. characters.Where(c => string.Equals(c.Faction, faction, StringComparison.Ordinal)).Select(c => c.Id)];
}
