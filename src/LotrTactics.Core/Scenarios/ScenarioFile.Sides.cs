using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Sides and what comes of them (design §5, §9, ADR-0009). A scenario declares its sides, each with an id, which the rest
/// of its data names it by, and a name, which reports print, and which pairs of them are hostile:
/// <code>
/// "sides": [
///   { "id": "west", "name": "the West",
///     "templates": {                   // optional: see ScenarioFile.Dispositions.cs and ScenarioFile.EndingRule.cs
///       "joins": "{date}: {faction} ...",   // a faction joining this side
///       "wins": "{date}: ..." } },          // the ending rule leaving this side standing
///   { "id": "shadow", "name": "the Shadow" }
/// ],
/// "hostility": [ ["west", "shadow"] ]   // pairs of side ids, each pair once, in either order
/// </code>
/// There are no default sides: every scenario declares its own. "neutral" is on no side, and no side may take it, nor
/// "either", which an incident's side filter uses for any side. For now a scenario declares exactly two sides, hostile to
/// each other, so that a single disposition still says where a faction stands. Everything else in the data that names a
/// side names it by its id, or "neutral" where being on no side makes sense.
/// A faction's <c>"disposition"</c>, from -100 to 100, toward the first side and so away from the second, puts its
/// members on a side; a factionless character carries their own. Once any character is on a side, or the scenario can put one on a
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
    /// <summary>The words a side's id may not be: "neutral", which is no side, and "either", which is any.</summary>
    private static readonly string[] NotSideIds = [Side.NeutralId, "either"];

    /// <summary>Reads the sides the scenario declares and the pairs of them that are hostile when a run starts.</summary>
    private static Sides SidesOf(IReadOnlyList<SideData>? data, IReadOnlyList<IReadOnlyList<string>>? hostility)
    {
        if (data is null || data.Count == 0)
        {
            throw new FormatException("sides must declare at least one side, but declares none.");
        }

        var declared = new List<Side>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"sides[{i}]";
            if (NotSideIds.Contains(data[i].Id, StringComparer.Ordinal))
            {
                throw new FormatException(
                    $"{where}.id is '{data[i].Id}', which no side may take: \"neutral\" means on no side, and \"either\" any side.");
            }

            if (UniqueIds.Problem(data[i].Id, where, seen.Add) is { } problem)
            {
                throw new FormatException(problem);
            }

            declared.Add(new Side(data[i].Id, data[i].Name));
        }

        var pairs = new List<HostilePair>();
        for (int i = 0; i < (hostility ?? []).Count; i++)
        {
            string where = $"hostility[{i}]";
            var pair = hostility![i];
            if (pair.Count != 2)
            {
                throw new FormatException($"{where} must name two sides, but names {pair.Count}.");
            }

            var (first, second) = (DeclaredSide(pair[0], $"{where}[0]"), DeclaredSide(pair[1], $"{where}[1]"));
            if (first == second)
            {
                throw new FormatException($"{where} makes '{first.Id}' hostile to itself, but a side cannot be hostile to itself.");
            }

            int named = pairs.FindIndex(p => p.Between(first, second));
            if (named >= 0)
            {
                throw new FormatException($"{where} names '{first.Id}' and '{second.Id}', which hostility[{named}] already names.");
            }

            pairs.Add(new HostilePair(first, second));
        }

        if (declared.Count != 2)
        {
            throw new FormatException($"sides must declare exactly two sides, hostile to each other, for now, but declares {declared.Count}.");
        }

        if (pairs.Count == 0)
        {
            throw new FormatException(
                $"hostility must make the scenario's two sides hostile to each other, for now, but names no pair: add [\"{declared[0].Id}\", \"{declared[1].Id}\"].");
        }

        return new Sides(declared, pairs);

        Side DeclaredSide(string id, string where) =>
            declared.Find(s => string.Equals(s.Id, id, StringComparison.Ordinal))
            ?? throw new FormatException($"{where} names '{id}', which is not one of the scenario's sides ({IdsOf(declared)}).");
    }

    /// <summary>
    /// The side <paramref name="id"/> names at <paramref name="where"/>: one the scenario declares, or neutral for
    /// "neutral".
    /// </summary>
    private static Side SideNamed(Sides sides, string id, string where) =>
        sides.Find(id)
        ?? throw new FormatException($"{where} names '{id}', which is not one of the scenario's sides ({IdsOf(sides.Declared)}) or \"neutral\".");

    /// <summary>The ids of <paramref name="sides"/>, quoted, for an error message.</summary>
    private static string IdsOf(IEnumerable<Side> sides) => string.Join(", ", sides.Select(s => $"'{s.Id}'"));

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
    private static bool HasSides(List<Character> characters, List<Faction> factions, Sides sides) =>
        characters.Any(c => !StartingSideOf(c, factions, sides).IsNeutral);

    /// <summary>
    /// The side <paramref name="character"/> starts a run on: their faction's, from its disposition, or for a factionless
    /// character, the one their own disposition gives (<see cref="Sides.SideAt"/>).
    /// </summary>
    private static Side StartingSideOf(Character character, List<Faction> factions, Sides sides) =>
        sides.SideAt(factions.Find(f => f.Members.Contains(character.Id, StringComparer.Ordinal))?.Disposition ?? character.Disposition);

    /// <summary>The side the faction <paramref name="faction"/> starts a run on, from its disposition.</summary>
    private static Side StartingSideOf(string faction, IReadOnlyList<Faction> factions, Sides sides) =>
        sides.SideAt(factions.First(f => string.Equals(f.Id, faction, StringComparison.Ordinal)).Disposition);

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

    /// <param name="Templates">The side's own templates, each optional here and needed as the rest of the scenario says.</param>
    private sealed record SideData(string Id, string Name, SideTemplatesData? Templates = null);

    /// <param name="Joins">A faction joining the side: see ScenarioFile.Dispositions.cs.</param>
    /// <param name="Wins">The ending rule leaving the side standing: see ScenarioFile.EndingRule.cs.</param>
    private sealed record SideTemplatesData(string? Joins = null, string? Wins = null);
}
