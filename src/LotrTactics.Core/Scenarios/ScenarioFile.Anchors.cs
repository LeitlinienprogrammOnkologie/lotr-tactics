using System.Text.Json.Serialization;
using LotrTactics.Core.Anchors;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The scenario's anchors (design §4). Each one's shape:
/// <code>
/// {
///   "id": "...",
///   "name": "...",
///   "probability": 0.8,                              // the base probability, from 0 to 1
///   "hinge": true, "source": "...", "follows": "anchor-id",   // optional, see ScenarioFile.Hinges.cs
///   "preconditions": [                               // optional: all must hold for the anchor to roll
///     { "kind": "atPlace", "characters": [ "character-id", ... ], "place": "place-id" },
///     { "kind": "dateWindow", "from": "28 September 3018", "to": "5 October 3018" },   // inclusive; either may be left out
///     { "kind": "fired", "anchor": "anchor-id" },
///     { "kind": "notFired", "anchor": "anchor-id" },                                     // not rolled yet, or rolled and missed
///     { "kind": "battleAt", "place": "place-id" },                                       // a battle or siege is fought there that day
///     { "kind": "placeOwned", "place": "place-id", "faction": "faction-id" },            // or "side": a side's id or "neutral"
///     { "kind": "armyAt", "army": "army-id", "place": "place-id" },                      // a scenario army or one an anchor adds
///     { "kind": "onSide", "faction": "faction-id", "side": "side-id" },                  // or "neutral": the faction's side now
///     { "kind": "hostility", "sides": ["side-id", "side-id"], "hostile": true },         // or false: whether the two are hostile now
///     { "kind": "itemDestruction", ... }, { "kind": "heldBy", ... }                      // see ScenarioFile.ItemPreconditions.cs
///   ],
///   "effects": [                                     // optional: applied in order when it fires
///     { "kind": "moveCharacter", "character": "character-id", "place": "place-id" },
///     { "kind": "joinCompany", "character": "character-id", "companyOf": "character-id" },
///     { "kind": "leaveCompany", "character": "character-id" },
///     ...                                            // and the effects in ScenarioFile.AnchorEffects.cs, ScenarioFile.ArmyEffects.cs,
///                                                    // ScenarioFile.Dispositions.cs and ScenarioFile.Hostility.cs
///   ],
///   "template": "{date}: ..."
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static ScenarioList<Anchor> Anchors(
        ScenarioList<AnchorData> data, Calendar calendar, List<Character> characters, Map map, List<Item> items, List<Faction> factions, Sides sides)
    {
        new SeenIds().AddAll(data, a => a.Id);
        var ids = data.Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
        var anchors = new List<Anchor>();
        for (int i = 0; i < data.Count; i++)
        {
            string where = data.WhereIs(i);
            var anchor = data[i];
            if (anchor.Probability is not (>= 0 and <= 1))
            {
                throw new FormatException($"{where}.probability must be from 0 to 1, but is {anchor.Probability}.");
            }

            var preconditions = (anchor.Preconditions ?? [])
                .Select((p, n) => Precondition(p, $"{where}.preconditions[{n}]", anchor.Id, ids, calendar, characters, map, items, factions, sides))
                .ToList();
            var effects = (anchor.Effects ?? [])
                .Select((e, n) => Effect(e, $"{where}.effects[{n}]", characters, map, items, factions, sides))
                .ToList();
            anchors.Add(new Anchor(
                anchor.Id,
                anchor.Name,
                anchor.Probability,
                preconditions,
                effects,
                At($"{where}.template", () => ChronicleTemplate.Parse(anchor.Template, ChronicleSlots.Date).As("anchor")))
            {
                Arc = data.ArcOf(i),
                Hinge = anchor.Hinge,
                Source = anchor.Source,
                Follows = anchor.Follows,
            });
        }

        var made = data.As(anchors);
        CheckFollows(made);
        return made;
    }

    /// <param name="self">The id of the anchor the precondition belongs to, or null for a verdict's condition.</param>
    /// <param name="anchors">The ids of all the scenario's anchors.</param>
    private static AnchorPrecondition Precondition(
        PreconditionData data,
        string where,
        string? self,
        HashSet<string> anchors,
        Calendar calendar,
        List<Character> characters,
        Map map,
        List<Item> items,
        List<Faction> factions,
        Sides sides) =>
        data switch
        {
            AtPlaceData at => new CharactersAtPlace(
                at.Characters.Count > 0
                    ? at.Characters.Select((c, n) => CharacterIn(characters, c, $"{where}.characters[{n}]")).ToList()
                    : throw new FormatException($"{where}.characters must name at least one character."),
                PlaceOn(map, at.Place, $"{where}.place")),
            DateWindowData window => DateWindowOn(calendar, window, where),
            FiredData fired => new AnchorFired(OtherAnchor(anchors, self, fired.Anchor, $"{where}.anchor")),
            NotFiredData notFired => new AnchorNotFired(OtherAnchor(anchors, self, notFired.Anchor, $"{where}.anchor")),
            BattleAtData battle => new BattleAt(PlaceOn(map, battle.Place, $"{where}.place")),
            PlaceOwnedData owned => PlaceOwnedOf(owned, where, map, factions, sides),
            ArmyAtData army => new ArmyAt(army.Army, PlaceOn(map, army.Place, $"{where}.place")),
            OnSideData onSide => OnSideOf(onSide, where, factions, sides),
            HostilityData hostility => SidesHostileOf(hostility, where, sides),
            ItemDestructionData destruction => ItemDestroyedOf(destruction, where, items),
            HeldByData heldBy => HeldByOf(heldBy, where, characters, items, sides),
            _ => throw new FormatException($"{where} has a kind this version cannot read."),
        };

    private static PlaceOwned PlaceOwnedOf(PlaceOwnedData data, string where, Map map, List<Faction> factions, Sides sides)
    {
        return new PlaceOwned(OwnerTestOf(data.Place, data.Faction, data.Side, where, map, factions, sides));
    }

    private static DateWindow DateWindowOn(Calendar calendar, DateWindowData data, string where)
    {
        var from = data.From is { } f ? At($"{where}.from", () => calendar.Parse(f)) : (CalendarDate?)null;
        var to = data.To is { } t ? At($"{where}.to", () => calendar.Parse(t)) : (CalendarDate?)null;
        if (from is null && to is null)
        {
            throw new FormatException($"{where} needs a \"from\" date, a \"to\" date or both.");
        }

        if (from > to)
        {
            throw new FormatException($"{where} starts on {data.From}, which is after it ends on {data.To}.");
        }

        return new DateWindow(from, to);
    }

    private static string OtherAnchor(HashSet<string> anchors, string? self, string anchor, string where)
    {
        if (string.Equals(anchor, self, StringComparison.Ordinal))
        {
            throw new FormatException($"{where} names the anchor itself, which rolls only once.");
        }

        return anchors.Contains(anchor)
            ? anchor
            : throw new FormatException($"{where} names '{anchor}', which is not one of the scenario's anchors.");
    }

    private static AnchorEffect Effect(
        EffectData data, string where, List<Character> characters, Map map, List<Item> items, List<Faction> factions, Sides sides) =>
        data switch
        {
            MoveCharacterData move => new MoveCharacter(
                CharacterIn(characters, move.Character, $"{where}.character"),
                PlaceOn(map, move.Place, $"{where}.place")),
            JoinCompanyData join => new JoinCompany(
                CharacterIn(characters, join.Character, $"{where}.character"),
                string.Equals(join.CompanyOf, join.Character, StringComparison.Ordinal)
                    ? throw new FormatException($"{where}.companyOf names '{join.CompanyOf}', the character who joins.")
                    : CharacterIn(characters, join.CompanyOf, $"{where}.companyOf")),
            LeaveCompanyData leave => new LeaveCompany(CharacterIn(characters, leave.Character, $"{where}.character")),
            ChangeStateData change => ChangeStateOf(change, where, characters, sides),
            TransferItemData transfer => TransferItemOf(transfer, where, characters, items),
            DestroyItemData destroy => DestroyItemOf(destroy, where, characters, items),
            AdjustPoolData adjust => AdjustPoolOf(adjust, where, characters, sides),
            RewriteGoalsData rewrite => RewriteGoalsOf(rewrite, where, characters, map, items),
            PlantBeliefData plant => PlantBeliefOf(plant, where, characters, map, items, factions),
            AddArmyData add => AddArmyOf(add, where, characters, map, factions),
            RemoveArmyData remove => new RemoveArmy(remove.Army),
            AdjustArmyData adjust => AdjustArmyOf(adjust, where),
            RewriteArmyGoalsData rewrite => RewriteArmyGoalsOf(rewrite, where, characters, map),
            ShiftDispositionData shift => ShiftDispositionOf(shift, where, factions, sides),
            SetHostilityData set => SetHostilityOf(set, where, sides),
            _ => throw new FormatException($"{where} has a kind this version cannot read."),
        };

    private sealed record AnchorData(
        string Id,
        string Name,
        double Probability,
        string Template,
        IReadOnlyList<PreconditionData>? Preconditions = null,
        IReadOnlyList<EffectData>? Effects = null,
        bool Hinge = false,
        string? Source = null,
        string? Follows = null);

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(AtPlaceData), "atPlace")]
    [JsonDerivedType(typeof(DateWindowData), "dateWindow")]
    [JsonDerivedType(typeof(FiredData), "fired")]
    [JsonDerivedType(typeof(NotFiredData), "notFired")]
    [JsonDerivedType(typeof(BattleAtData), "battleAt")]
    [JsonDerivedType(typeof(PlaceOwnedData), "placeOwned")]
    [JsonDerivedType(typeof(ArmyAtData), "armyAt")]
    [JsonDerivedType(typeof(OnSideData), "onSide")]
    [JsonDerivedType(typeof(HostilityData), "hostility")]
    [JsonDerivedType(typeof(ItemDestructionData), "itemDestruction")]
    [JsonDerivedType(typeof(HeldByData), "heldBy")]
    private abstract record PreconditionData;

    private sealed record AtPlaceData(IReadOnlyList<string> Characters, string Place) : PreconditionData;

    private sealed record DateWindowData(string? From = null, string? To = null) : PreconditionData;

    private sealed record FiredData(string Anchor) : PreconditionData;

    private sealed record NotFiredData(string Anchor) : PreconditionData;

    private sealed record BattleAtData(string Place) : PreconditionData;

    private sealed record PlaceOwnedData(string Place, string? Faction = null, string? Side = null) : PreconditionData;

    private sealed record ArmyAtData(string Army, string Place) : PreconditionData;

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(MoveCharacterData), "moveCharacter")]
    [JsonDerivedType(typeof(JoinCompanyData), "joinCompany")]
    [JsonDerivedType(typeof(LeaveCompanyData), "leaveCompany")]
    [JsonDerivedType(typeof(ChangeStateData), "changeState")]
    [JsonDerivedType(typeof(TransferItemData), "transferItem")]
    [JsonDerivedType(typeof(DestroyItemData), "destroyItem")]
    [JsonDerivedType(typeof(AdjustPoolData), "adjustPool")]
    [JsonDerivedType(typeof(RewriteGoalsData), "rewriteGoals")]
    [JsonDerivedType(typeof(PlantBeliefData), "plantBelief")]
    [JsonDerivedType(typeof(AddArmyData), "addArmy")]
    [JsonDerivedType(typeof(RemoveArmyData), "removeArmy")]
    [JsonDerivedType(typeof(AdjustArmyData), "adjustArmy")]
    [JsonDerivedType(typeof(RewriteArmyGoalsData), "rewriteArmyGoals")]
    [JsonDerivedType(typeof(ShiftDispositionData), "shiftDisposition")]
    [JsonDerivedType(typeof(SetHostilityData), "setHostility")]
    private abstract record EffectData;

    private sealed record MoveCharacterData(string Character, string Place) : EffectData;

    private sealed record JoinCompanyData(string Character, string CompanyOf) : EffectData;

    private sealed record LeaveCompanyData(string Character) : EffectData;
}
