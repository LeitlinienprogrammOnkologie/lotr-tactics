using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Anchors;

/// <summary>
/// A canonical event that rolls only when its preconditions arise in a run, then fires with a probability (design §4,
/// ADR-0001). It rolls at most once: on the first tick all its <paramref name="Preconditions"/> hold, it fires with
/// <paramref name="Probability"/>, and either way it never rolls again. When it fires, its <paramref name="Template"/>
/// writes a chronicle entry and its <paramref name="Effects"/> apply in order. Every anchor is scenario data
/// (ADR-0005).
/// </summary>
/// <param name="Name">How the anchor is named to people, for example in a list of anchors or a batch report.</param>
/// <param name="Probability">The base probability of firing when it rolls, from 0 to 1, before any fate placement.</param>
/// <param name="Template">The entry written when the anchor fires. Slot: <c>{date}</c>.</param>
public sealed record Anchor(
    string Id,
    string Name,
    double Probability,
    IReadOnlyList<AnchorPrecondition> Preconditions,
    IReadOnlyList<AnchorEffect> Effects,
    ChronicleTemplate Template)
{
    /// <summary>
    /// The arc it belongs to, as it is named to people: the one its file names, or null in the scenario file itself (spec
    /// "Scenarios in folders"). Nothing in a run reads it.
    /// </summary>
    public string? Arc { get; init; }
}

/// <summary>An anchor having rolled on <paramref name="Tick"/>, with the probability it rolled at and whether it fired.</summary>
public sealed record AnchorRoll(string Anchor, int Tick, double Probability, bool Fired);
