using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Faction leaders and their lines of succession (design §5). A faction may name its leader, and after them, in order,
/// who takes over once the leader is killed or leaves Middle-earth:
/// <code>
/// "factions": [ {
///   ...,
///   "leader": "character-id",                     // optional: a member of the faction
///   "succession": [ "character-id", ... ]         // optional, only with a leader: members, in order, each named once
/// } ]
/// </code>
/// A scenario where a faction has a leader needs the template:
/// <code>
/// "templates": {
///   "succession": "{date}: {character} ... {faction} ..."   // {character} is the new leader
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>
    /// <paramref name="factions"/> with the leaders and lines of succession <paramref name="data"/> gives them: each
    /// named a member of the faction, and named once in its line.
    /// </summary>
    private static List<Faction> WithLeaders(List<Faction> factions, IReadOnlyList<FactionData> data, List<Character> characters)
    {
        return [.. factions.Select((faction, i) => WithLeader(faction, data[i], $"factions[{i}]"))];

        Faction WithLeader(Faction faction, FactionData data, string where)
        {
            if (data.Leader is not { } leader)
            {
                return data.Succession is null
                    ? faction
                    : throw new FormatException($"{where}.succession names who succeeds the faction's leader, but the faction has no \"leader\".");
            }

            var line = new List<string> { Member(leader, $"{where}.leader") };
            var succession = data.Succession ?? [];
            for (int s = 0; s < succession.Count; s++)
            {
                string successor = Member(succession[s], $"{where}.succession[{s}]");
                if (line.Contains(successor, StringComparer.Ordinal))
                {
                    throw new FormatException($"{where}.succession[{s}] names '{successor}', who is named already in the faction's line of succession.");
                }

                line.Add(successor);
            }

            return faction with { Leader = leader, Succession = line[1..] };

            string Member(string character, string at) =>
                faction.Members.Contains(CharacterIn(characters, character, at), StringComparer.Ordinal)
                    ? character
                    : throw new FormatException($"{at} names '{character}', who is not a member of the faction '{faction.Id}'.");
        }
    }

    /// <summary>Reads the template for a faction's leader being succeeded, needed once a faction has a leader.</summary>
    private static ScenarioTemplates WithSuccessionTemplate(ScenarioTemplates templates, TemplatesData data, List<Faction> factions)
    {
        int led = factions.FindIndex(f => f.Leader is not null);
        return templates with
        {
            Succession = data.Succession is { } text
                ? At("templates.succession", () => ChronicleTemplate.Parse(text, ChronicleSlots.Date, ChronicleSlots.Faction, ChronicleSlots.Character).As("succession"))
                : led >= 0 ? throw new FormatException($"templates.succession is needed, because factions[{led}] has a leader.")
                : null,
        };
    }
}
