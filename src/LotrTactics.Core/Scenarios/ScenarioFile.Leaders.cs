using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Army leaders (spec "World model additions"): an army's optional <c>"leader"</c>, in <c>"armies"</c> or in an
/// <c>"addArmy"</c> effect (see ScenarioFile.Armies.cs), names a character on the army's side who leads no other army. For
/// an army an anchor adds, the leader may start on another side if their faction's side and the army's can change against
/// each other (ScenarioFile.SideChanges.cs): they lead it only if they are on its side when it joins the run.
/// The leader of an army the scenario fields starts in a company at the army's place, and no two of those leaders start
/// in the same company. A scenario where an army can have a leader needs the template:
/// <code>
/// "templates": {
///   "armyLeaderless": "{date}: {army} ... {character} ..."   // an army going on without its leader, named by {character}
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>
    /// Checks the leaders of the scenario's armies and of those its anchors add, which are read before the factions'
    /// sides are known to the armies. <paramref name="movedBy"/> is where the scenario first says something that can move a
    /// disposition, or null.
    /// </summary>
    private static void CheckArmyLeaders(
        List<Anchor> anchors, List<Army> armies, List<Character> characters, List<Company> companies, List<Faction> factions, string? movedBy)
    {
        var led = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (army, where) in LedArmies(anchors, armies))
        {
            string leader = army.Leader!;
            var armySide = SideOf(factions.Find(f => string.Equals(f.Id, army.Faction, StringComparison.Ordinal))!.Disposition);
            var faction = factions.Find(f => f.Members.Contains(leader, StringComparer.Ordinal));
            var side = SideOf(faction?.Disposition ?? characters.Find(c => string.Equals(c.Id, leader, StringComparison.Ordinal))!.Disposition);
            bool addedLater = !armies.Contains(army);
            if (side != armySide && !(addedLater && SidesCanChange(faction?.Id, army.Faction, factions, movedBy)))
            {
                throw new FormatException(
                    $"{where}.leader names '{leader}', who is on the {Name(side)} side, but the army's faction '{army.Faction}' is on the {Name(armySide)} side.");
            }

            if (!led.TryAdd(leader, army.Id))
            {
                throw new FormatException($"{where}.leader names '{leader}', who already leads the army '{led[leader]}'.");
            }
        }

        var companyLeaders = new Dictionary<string, Army>(StringComparer.Ordinal);
        for (int i = 0; i < armies.Count; i++)
        {
            if (armies[i].Leader is not { } leader)
            {
                continue;
            }

            string where = $"armies[{i}]";
            var company = companies.Find(c => c.Has(leader))!;
            if (company.Position != armies[i].Position)
            {
                throw new FormatException(
                    $"{where}.leader names '{leader}', whose company '{company.Id}' starts at '{PlaceOf(company.Position)}', not at the army's place '{PlaceOf(armies[i].Position)}'.");
            }

            if (!companyLeaders.TryAdd(company.Id, armies[i]))
            {
                var other = companyLeaders[company.Id];
                throw new FormatException(
                    $"{where}.leader names '{leader}', who travels in the company '{company.Id}' with '{other.Leader}', the leader of the army '{other.Id}'.");
            }
        }

        static Side SideOf(int disposition) => Dispositions.SideOf(disposition);

        static string Name(Side side) => side.ToString().ToLowerInvariant();

        static string PlaceOf(Position position) => ((AtPlace)position).Place;
    }

    /// <summary>Reads the template for an army losing its leader, needed once an army can have one.</summary>
    private static ScenarioTemplates WithLeaderTemplate(ScenarioTemplates templates, TemplatesData data, List<Anchor> anchors, List<Army> armies)
    {
        string? neededBy = LedArmies(anchors, armies).Select(a => a.Where).FirstOrDefault();
        return templates with
        {
            ArmyLeaderless = data.ArmyLeaderless is { } text
                ? At("templates.armyLeaderless", () => ChronicleTemplate.Parse(text, ChronicleSlots.Date, ChronicleSlots.Army, ChronicleSlots.Character).As("armyLeaderless"))
                : neededBy is not null ? throw new FormatException($"templates.armyLeaderless is needed, because {neededBy} has a leader.")
                : null,
        };
    }

    /// <summary>Every army with a leader, the scenario's first and then those the anchors add, with where it is written.</summary>
    private static IEnumerable<(Army Army, string Where)> LedArmies(List<Anchor> anchors, List<Army> armies) =>
        armies.Select((army, i) => (Army: army, Where: $"armies[{i}]"))
            .Concat(EffectsOf(anchors).Where(e => e.Effect is AddArmy).Select(e => (((AddArmy)e.Effect).Army, $"{e.Where}.army")))
            .Where(a => a.Army.Leader is not null);
}
