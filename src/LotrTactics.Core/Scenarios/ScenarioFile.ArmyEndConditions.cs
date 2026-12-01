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
        string place = PlaceOn(map, data.Place, $"{where}.place");
        var (faction, side) = FactionOrSide(data.Faction, data.Side, where, factions);
        string? owner = places.FirstOrDefault(p => string.Equals(p.Place, place, StringComparison.Ordinal))?.Owner;
        bool holdsAtStart = owner is not null
            && (faction is null
                ? Dispositions.SideOf(factions.First(f => string.Equals(f.Id, owner, StringComparison.Ordinal)).Disposition) == side
                : string.Equals(owner, faction, StringComparison.Ordinal));
        if (holdsAtStart)
        {
            throw new FormatException($"{where}.place names '{place}', which '{owner}' owns when a run starts, so every run would end on its first day.");
        }

        return new OwnedByEndCondition(
            data.Id,
            place,
            faction,
            side,
            At($"{where}.template", () => ChronicleTemplate.Parse(data.Template, ChronicleSlots.Date, ChronicleSlots.Place, ChronicleSlots.Faction)));
    }

    private static ArmiesBrokenEndCondition ArmiesBroken(
        ArmiesBrokenEndConditionData data, string where, IReadOnlyList<Faction> factions, IReadOnlyList<Army> armies, IReadOnlyList<Anchor> anchors)
    {
        string faction = FactionIn([.. factions.Select(f => f.Id)], data.Faction, $"{where}.faction");
        var fielded = armies.Concat(anchors.SelectMany(a => a.Effects.OfType<AddArmy>().Select(add => add.Army)));
        if (!fielded.Any(a => string.Equals(a.Faction, faction, StringComparison.Ordinal)))
        {
            throw new FormatException($"{where}.faction names '{faction}', which fields no army, so its armies could never be broken.");
        }

        return new ArmiesBrokenEndCondition(
            data.Id,
            faction,
            At($"{where}.template", () => ChronicleTemplate.Parse(data.Template, ChronicleSlots.Date, ChronicleSlots.Faction)));
    }

    /// <summary>
    /// The faction or the side an owner must be, read from <paramref name="faction"/> and <paramref name="side"/>, of
    /// which exactly one must be given.
    /// </summary>
    private static (string? Faction, Side? Side) FactionOrSide(string? faction, string? side, string where, IReadOnlyList<Faction> factions) =>
        (faction, side) switch
        {
            ({ } named, null) => (FactionIn([.. factions.Select(f => f.Id)], named, $"{where}.faction"), null),
            (null, { } sideName) => (null, SideNamed(sideName, $"{where}.side")),
            (null, null) => throw new FormatException($"{where} must name a faction or a side."),
            _ => throw new FormatException($"{where} names both a faction and a side, but must name only one."),
        };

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
