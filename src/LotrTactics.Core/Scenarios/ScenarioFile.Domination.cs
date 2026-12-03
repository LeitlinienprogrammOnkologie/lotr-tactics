using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Characters who start a run dominated (design §5, spec "Domination"): subdued, held by a named character, their
/// dominator, at the same place.
/// <code>
/// "characters": [ {
///   ...,
///   "dominatedBy": "character-id"    // optional: another character, whose company starts at the same place, who is
///                                    // not on the same side and who is not dominated themselves; neutral is no
///                                    // side, so a neutral may dominate a neutral
/// } ]
/// </code>
/// A scenario where a character starts dominated needs the template:
/// <code>
/// "templates": {
///   "dominationEnds": "{date}: {character} ... {dominator} ..."   // {character} goes free of {dominator}'s hold, and
///                                                                 // may name {place}, where {character} stands
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>
    /// Checks that each character who starts dominated is held by another character, whose company starts at the same
    /// place, who isn't on the same side as the sides stand at the start, and who doesn't start dominated themselves.
    /// Neutral is no side, so a neutral may dominate a neutral.
    /// </summary>
    private static void CheckDominators(ScenarioList<Character> characters, List<Company> companies, List<Faction> factions, Sides sides)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            var character = characters[i];
            if (character.DominatedBy is not { } dominator)
            {
                continue;
            }

            string where = $"{characters.WhereIs(i)}.dominatedBy";
            var holding = characters.Find(c => string.Equals(c.Id, CharacterIn(characters, dominator, where), StringComparison.Ordinal))!;
            if (string.Equals(dominator, character.Id, StringComparison.Ordinal))
            {
                throw new FormatException($"{where} names '{dominator}', who cannot dominate themselves.");
            }

            if (holding.DominatedBy is not null)
            {
                throw new FormatException($"{where} names '{dominator}', who starts dominated themselves.");
            }

            var side = StartingSideOf(character, factions, sides);
            if (!side.IsNeutral && StartingSideOf(holding, factions, sides) == side)
            {
                throw new FormatException($"{where} names '{dominator}', who is on the {side.Name} side, as '{character.Id}' is.");
            }

            string at = PlaceAtStart(character.Id), dominatorAt = PlaceAtStart(dominator);
            if (!string.Equals(at, dominatorAt, StringComparison.Ordinal))
            {
                throw new FormatException($"{where} names '{dominator}', who starts at '{dominatorAt}', not at '{at}' where '{character.Id}' does.");
            }
        }

        string PlaceAtStart(string character) => ((AtPlace)companies.Find(c => c.Has(character))!.Position).Place;
    }

    /// <summary>Reads the template for a dominated character going free, needed once a character starts dominated.</summary>
    private static ScenarioTemplates WithDominationTemplate(ScenarioTemplates templates, TemplatesData data, ScenarioList<Character> characters)
    {
        int dominated = characters.FindIndex(c => c.DominatedBy is not null);
        return templates with
        {
            DominationEnds = NeededTemplate(
                "dominationEnds",
                data.DominationEnds,
                dominated >= 0 ? $"{characters.WhereIs(dominated)}.dominatedBy" : null,
                ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Dominator, ChronicleSlots.Place),
        };
    }
}
