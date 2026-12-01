using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Holds once the owner of <paramref name="Owner"/>'s place passes it at the end of a tick. Template slots:
/// <c>{date}</c>, <c>{place}</c> and <c>{faction}</c> for the place's owner.
/// </summary>
public sealed record OwnedByEndCondition(string Id, OwnerTest Owner, ChronicleTemplate Template) : EndCondition(Id, Template);

/// <summary>
/// Holds once <paramref name="Faction"/> has fielded armies and none of them remain at the end of a tick: each has
/// routed, been destroyed or been removed by an anchor (spec "End conditions"). An army that retreated remains, and so
/// does one an anchor has yet to add. Template slots: <c>{date}</c> and <c>{faction}</c>.
/// </summary>
/// <param name="Faction">The id of the faction whose armies must all be gone.</param>
public sealed record ArmiesBrokenEndCondition(string Id, string Faction, ChronicleTemplate Template) : EndCondition(Id, Template);
