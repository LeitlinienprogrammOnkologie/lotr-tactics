using LotrTactics.Core.Anchors;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Verdicts;

/// <summary>
/// What decides a scenario's war for a side (design §10, ADR-0003, amended): the first one in scenario order whose
/// <paramref name="Conditions"/> all hold at the end of a day gives the run its <see cref="Verdict"/>. Every one is
/// scenario data (ADR-0005).
/// </summary>
/// <param name="Side">The side it decides the war for: one the scenario declares, never neutral.</param>
/// <param name="Conditions">What must hold, as an anchor's preconditions say it: at least one.</param>
/// <param name="Template">The entry written when it gives the verdict. Slot: <c>{date}</c>.</param>
public sealed record VerdictCondition(string Id, Side Side, IReadOnlyList<AnchorPrecondition> Conditions, ChronicleTemplate Template);

/// <summary>
/// The verdict of a run: on <paramref name="Tick"/>, its war was decided for <paramref name="Side"/>. A run records one at
/// most, the first, and never changes it.
/// </summary>
/// <param name="Id">
/// The id of the verdict condition that gave it, or the ending rule's own ending, such as <c>west-wins</c>
/// (<see cref="Scenarios.EndingRule.Wins"/>), if the rule left the side the last one standing before any condition held.
/// </param>
public sealed record Verdict(string Id, Side Side, int Tick);
