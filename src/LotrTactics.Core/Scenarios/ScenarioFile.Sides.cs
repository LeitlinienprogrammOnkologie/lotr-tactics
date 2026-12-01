using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Sides and what comes of them (design §5, §9). A faction's <c>"disposition"</c>, from -100 to 100, puts its members on
/// a side; a factionless character carries their own. Once any character is on a side, or the scenario can put one on a
/// side by moving a disposition (ScenarioFile.SideChanges.cs), encounters and changes of state can happen, so the scenario
/// needs their templates:
/// <code>
/// "templates": {
///   "encounterAtPlace": "{date}: {searcher} ... {company} ... {place}.",
///   "encounterOnRoute": "{date}: {searcher} ... {company} ... {from} ... {to}.",
///   "subdued": "{date}: {character} ... {company}.",    // the company now holding them
///   "killed": "{date}: {character} ... {company}.",     // the company that killed them
///   "escape": "{date}: {character} ... {company}."      // the company that held them
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static int Disposition(int? value, string where) =>
        value switch
        {
            null => 0,
            >= Dispositions.Lowest and <= Dispositions.Highest => value.Value,
            _ => throw new FormatException($"{where} must be from {Dispositions.Lowest} to {Dispositions.Highest}, but is {value}."),
        };

    /// <summary>Only a factionless character carries a disposition of their own (design §5).</summary>
    private static void CheckOwnDispositions(IReadOnlyList<CharacterData> characters, List<Faction> factions)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            var character = characters[i];
            var faction = factions.Find(f => f.Members.Contains(character.Id, StringComparer.Ordinal));
            if (character.Disposition is not null && faction is not null)
            {
                throw new FormatException(
                    $"characters[{i}].disposition is only for a character in no faction, but '{character.Id}' shares the disposition of the faction '{faction.Id}'.");
            }
        }
    }

    /// <summary>Whether any character starts on a side, so that encounters and changes of state can happen.</summary>
    private static bool HasSides(List<Character> characters, List<Faction> factions) =>
        characters.Any(c => StartingSideOf(c, factions) != Side.Neutral);

    /// <summary>
    /// The side <paramref name="character"/> starts a run on: their faction's (<see cref="Faction.StartingSide"/>), or
    /// for a factionless character, the one their own disposition gives.
    /// </summary>
    private static Side StartingSideOf(Character character, List<Faction> factions) =>
        factions.Find(f => f.Members.Contains(character.Id, StringComparer.Ordinal)) is { } faction
            ? faction.StartingSide
            : Dispositions.SideOf(character.Disposition);

    private static ScenarioTemplates WithEncounterTemplates(ScenarioTemplates templates, TemplatesData data, bool hasSides)
    {
        return templates with
        {
            EncounterAtPlace = Needed(
                "encounterAtPlace", data.EncounterAtPlace, ChronicleSlots.Date, ChronicleSlots.Searcher, ChronicleSlots.Company, ChronicleSlots.Place),
            EncounterOnRoute = Needed(
                "encounterOnRoute", data.EncounterOnRoute,
                ChronicleSlots.Date, ChronicleSlots.Searcher, ChronicleSlots.Company, ChronicleSlots.From, ChronicleSlots.To),
            Subdued = Needed("subdued", data.Subdued, ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Company),
            Killed = Needed("killed", data.Killed, ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Company),
            Escape = Needed("escape", data.Escape, ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Company),
        };

        ChronicleTemplate? Needed(string key, string? text, params string[] slots) =>
            text is not null ? At($"templates.{key}", () => ChronicleTemplate.Parse(text, slots).As(key))
            : hasSides ? throw new FormatException($"templates.{key} is needed, because the scenario has characters on sides.")
            : null;
    }
}
