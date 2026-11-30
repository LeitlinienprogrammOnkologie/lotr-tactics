using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Holds once <paramref name="Item"/> is held by a character on <paramref name="Side"/> at the end of a tick: the side
/// they are on now, so a holder who has switched side counts for the side they joined. Template slots: <c>{date}</c>,
/// <c>{holder}</c> and <c>{item}</c>.
/// </summary>
public sealed record HeldByEndCondition(string Id, string Item, Side Side, ChronicleTemplate Template) : EndCondition(Id, Template);
