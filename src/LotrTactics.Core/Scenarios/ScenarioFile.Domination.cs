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
///                                    // on another side and who is not dominated themselves
/// } ]
/// </code>
/// A scenario where a character starts dominated needs the template:
/// <code>
/// "templates": {
///   "dominationEnds": "{date}: {character} ... {dominator} ..."   // {character} goes free of {dominator}'s hold
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>
    /// Checks that each character who starts dominated is held by another character, whose company starts at the same
    /// place, who is on another side as the sides stand at the start, and who doesn't start dominated themselves.
    /// </summary>
    private static void CheckDominators(List<Character> characters, List<Company> companies, List<Faction> factions)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            var character = characters[i];
            if (character.DominatedBy is not { } dominator)
            {
                continue;
            }

            string where = $"characters[{i}].dominatedBy";
            var holding = characters.Find(c => string.Equals(c.Id, CharacterIn(characters, dominator, where), StringComparison.Ordinal))!;
            if (string.Equals(dominator, character.Id, StringComparison.Ordinal))
            {
                throw new FormatException($"{where} names '{dominator}', who cannot dominate themselves.");
            }

            if (holding.DominatedBy is not null)
            {
                throw new FormatException($"{where} names '{dominator}', who starts dominated themselves.");
            }

            var side = SideAtStart(character);
            if (SideAtStart(holding) == side)
            {
                throw new FormatException($"{where} names '{dominator}', who is on the {side.ToString().ToLowerInvariant()} side, as '{character.Id}' is.");
            }

            string at = PlaceAtStart(character.Id), dominatorAt = PlaceAtStart(dominator);
            if (!string.Equals(at, dominatorAt, StringComparison.Ordinal))
            {
                throw new FormatException($"{where} names '{dominator}', who starts at '{dominatorAt}', not at '{at}' where '{character.Id}' does.");
            }
        }

        Side SideAtStart(Character character) =>
            Dispositions.SideOf(factions.Find(f => f.Members.Contains(character.Id, StringComparer.Ordinal))?.Disposition ?? character.Disposition);

        string PlaceAtStart(string character) => ((AtPlace)companies.Find(c => c.Has(character))!.Position).Place;
    }

    /// <summary>Reads the template for a dominated character going free, needed once a character starts dominated.</summary>
    private static ScenarioTemplates WithDominationTemplate(ScenarioTemplates templates, TemplatesData data, List<Character> characters)
    {
        int dominated = characters.FindIndex(c => c.DominatedBy is not null);
        return templates with
        {
            DominationEnds = data.DominationEnds is { } text
                ? At("templates.dominationEnds", () => ChronicleTemplate.Parse(text, ChronicleSlots.Date, ChronicleSlots.Character, ChronicleSlots.Dominator).As("dominationEnds"))
                : dominated >= 0 ? throw new FormatException($"templates.dominationEnds is needed, because characters[{dominated}] starts dominated.")
                : null,
        };
    }
}
