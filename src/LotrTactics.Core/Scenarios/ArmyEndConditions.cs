using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Holds once <paramref name="Place"/> is owned, at the end of a tick, by <paramref name="Faction"/>, or by a faction on
/// <paramref name="Side"/> (its side now); exactly one of the two is given. A place no one owns is owned by no side.
/// Template slots: <c>{date}</c>, <c>{place}</c> and <c>{faction}</c> for the place's owner.
/// </summary>
/// <param name="Faction">The id of the faction that must own the place, or null if <paramref name="Side"/> says instead.</param>
/// <param name="Side">The side whose factions own the place, or null if <paramref name="Faction"/> says instead.</param>
public sealed record OwnedByEndCondition(string Id, string Place, string? Faction, Side? Side, ChronicleTemplate Template)
    : EndCondition(Id, Template);

/// <summary>
/// Holds once <paramref name="Faction"/> has fielded armies and none of them remain at the end of a tick: each has
/// routed, been destroyed or been removed by an anchor (spec "End conditions"). An army that retreated remains, and so
/// does one an anchor has yet to add. Template slots: <c>{date}</c> and <c>{faction}</c>.
/// </summary>
/// <param name="Faction">The id of the faction whose armies must all be gone.</param>
public sealed record ArmiesBrokenEndCondition(string Id, string Faction, ChronicleTemplate Template) : EndCondition(Id, Template);
