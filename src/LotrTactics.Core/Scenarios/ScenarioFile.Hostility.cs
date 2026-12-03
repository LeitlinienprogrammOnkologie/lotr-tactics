using LotrTactics.Core.Anchors;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Hostility that changes during a run (spec "Sides and hostility"). An anchor's effect can make two declared sides
/// hostile to each other or end their hostility, and its precondition can be whether two sides are hostile:
/// <code>
/// { "kind": "setHostility", "sides": ["side-id", "side-id"],   // two different declared sides, in either order
///   "hostile": true }                                         // true to make them hostile, false to make peace
/// { "kind": "hostility", "sides": ["side-id", "side-id"],
///   "hostile": false }                                        // whether they are hostile when the anchor is considered
/// </code>
/// A change of hostility is a chronicle entry known to every faction, so a scenario whose anchors change it needs the
/// templates, each only once an anchor can make that change:
/// <code>
/// "templates": {
///   "becomeHostile": "{date}: {side} and {otherSide} ...",   // the two sides' names, in the order the effect names them
///   "makePeace": "{date}: {side} and {otherSide} ..."
/// }
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static SetHostility SetHostilityOf(SetHostilityData data, string where, Sides sides)
    {
        var (first, second) = TwoSides(data.Sides, where, sides);
        return new SetHostility(first, second, HostileOf(data.Hostile, where));
    }

    private static SidesHostile SidesHostileOf(HostilityData data, string where, Sides sides)
    {
        var (first, second) = TwoSides(data.Sides, where, sides);
        return new SidesHostile(first, second, HostileOf(data.Hostile, where));
    }

    /// <summary>The two different declared sides <paramref name="ids"/> names at <paramref name="where"/>.</summary>
    private static (Side First, Side Second) TwoSides(IReadOnlyList<string>? ids, string where, Sides sides)
    {
        if (ids is not { Count: 2 })
        {
            throw new FormatException($"{where}.sides must name two sides, but names {ids?.Count ?? 0}.");
        }

        var first = DeclaredSideNamed(sides, ids[0], $"{where}.sides[0]");
        var second = DeclaredSideNamed(sides, ids[1], $"{where}.sides[1]");
        return first != second
            ? (first, second)
            : throw new FormatException($"{where}.sides names '{first.Id}' twice, but a side cannot be hostile to itself.");
    }

    private static bool HostileOf(bool? hostile, string where) =>
        hostile ?? throw new FormatException($"{where}.hostile is needed: true for hostile, or false for at peace.");

    /// <summary>
    /// Reads the templates for a change of hostility: two sides becoming hostile, needed once an anchor can make two
    /// sides hostile, and making peace, needed once one can end their hostility. The error names the first such effect.
    /// </summary>
    private static ScenarioTemplates WithHostilityTemplates(ScenarioTemplates templates, TemplatesData data, ScenarioList<Anchor> anchors)
    {
        var effects = EffectsOf(anchors);
        return templates with
        {
            BecomeHostile = NeededTemplate(
                "becomeHostile", data.BecomeHostile, NeededBy(hostile: true), ChronicleSlots.Date, ChronicleSlots.Side, ChronicleSlots.OtherSide),
            MakePeace = NeededTemplate(
                "makePeace", data.MakePeace, NeededBy(hostile: false), ChronicleSlots.Date, ChronicleSlots.Side, ChronicleSlots.OtherSide),
        };

        string? NeededBy(bool hostile) =>
            effects.Where(e => e.Effect is SetHostility set && set.Hostile == hostile).Select(e => e.Where).FirstOrDefault();
    }

    private sealed record SetHostilityData(IReadOnlyList<string>? Sides = null, bool? Hostile = null) : EffectData;

    private sealed record HostilityData(IReadOnlyList<string>? Sides = null, bool? Hostile = null) : PreconditionData;
}
