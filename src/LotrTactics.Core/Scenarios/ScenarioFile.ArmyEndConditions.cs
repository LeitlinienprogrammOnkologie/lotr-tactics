using LotrTactics.Core.Anchors;
using LotrTactics.Core.Armies;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// End conditions on the war (spec "End conditions"), in <c>"endConditions"</c>:
/// <code>
/// { "kind": "ownedBy", "id": "...", "place": "place-id",
///   "faction": "faction-id",      // the faction that must own the place, or instead:
///   "side": "evil",               // "good", "evil" or "neutral": a faction on that side must own it
///   "template": "{date}: {place} ... {faction}." },  // {faction} is the place's owner
/// { "kind": "armiesBroken", "id": "...", "faction": "faction-id", "template": "{date}: {faction} ..." }
/// </code>
/// An "ownedBy" condition must not hold when the run starts. An "armiesBroken" condition must name a faction that fields
/// an army, in "armies" or through an anchor that adds one.
/// </summary>
public static partial class ScenarioFile
{
    private static OwnedByEndCondition OwnedBy(OwnedByEndConditionData data, string where, IReadOnlyList<Faction> factions, Map map, IReadOnlyList<ScenarioPlace> places)
    {
        var test = OwnerTestOf(data.Place, data.Faction, data.Side, where, map, factions);
        string? owner = places.FirstOrDefault(p => string.Equals(p.Place, test.Place, StringComparison.Ordinal))?.Owner;
        if (test.IsMetBy(owner, f => factions.First(x => string.Equals(x.Id, f, StringComparison.Ordinal)).StartingSide))
        {
            throw new FormatException($"{where}.place names '{test.Place}', which '{owner}' owns when a run starts, so every run would end on its first day.");
        }

        return new OwnedByEndCondition(
            data.Id,
            test,
            At($"{where}.template", () => ChronicleTemplate.Parse(data.Template, ChronicleSlots.Date, ChronicleSlots.Place, ChronicleSlots.Faction).As("ending")));
    }

    private static ArmiesBrokenEndCondition ArmiesBroken(
        ArmiesBrokenEndConditionData data, string where, IReadOnlyList<Faction> factions, IReadOnlyList<Army> armies, IReadOnlyList<Anchor> anchors)
    {
        string faction = FactionIn([.. factions.Select(f => f.Id)], data.Faction, $"{where}.faction");
        var fielded = Scenario.Fielded(armies, anchors);
        if (!fielded.Any(a => string.Equals(a.Faction, faction, StringComparison.Ordinal)))
        {
            throw new FormatException($"{where}.faction names '{faction}', which fields no army, so its armies could never be broken.");
        }

        return new ArmiesBrokenEndCondition(
            data.Id,
            faction,
            At($"{where}.template", () => ChronicleTemplate.Parse(data.Template, ChronicleSlots.Date, ChronicleSlots.Faction).As("ending")));
    }

    /// <summary>
    /// The test of who owns <paramref name="place"/>: by the faction <paramref name="faction"/> names or a faction on the
    /// side <paramref name="side"/> names, of which exactly one must be given.
    /// </summary>
    private static OwnerTest OwnerTestOf(string place, string? faction, string? side, string where, Map map, IReadOnlyList<Faction> factions) =>
        new(
            PlaceOn(map, place, $"{where}.place"),
            (faction, side) switch
            {
                ({ } named, null) => FactionIn([.. factions.Select(f => f.Id)], named, $"{where}.faction"),
                (null, { }) => null,
                (null, null) => throw new FormatException($"{where} must name a faction or a side."),
                _ => throw new FormatException($"{where} names both a faction and a side, but must name only one."),
            },
            side is { } sideName && faction is null ? SideNamed(sideName, $"{where}.side") : null);

    private static Side SideNamed(string side, string where) =>
        side switch
        {
            "good" => Side.Good,
            "evil" => Side.Evil,
            "neutral" => Side.Neutral,
            _ => throw new FormatException($"{where} must be \"good\", \"evil\" or \"neutral\", but is '{side}'."),
        };

    /// <summary>What the end conditions on the war refer to.</summary>
    private sealed record War(IReadOnlyList<Faction> Factions, IReadOnlyList<ScenarioPlace> Places, IReadOnlyList<Army> Armies, IReadOnlyList<Anchor> Anchors);

    private sealed record OwnedByEndConditionData(string Id, string Place, string Template, string? Faction = null, string? Side = null)
        : EndConditionData(Id, Template);

    private sealed record ArmiesBrokenEndConditionData(string Id, string Faction, string Template) : EndConditionData(Id, Template);
}
