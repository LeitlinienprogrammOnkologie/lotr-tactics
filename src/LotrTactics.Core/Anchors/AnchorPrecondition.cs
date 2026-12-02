using LotrTactics.Core.Calendars;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Anchors;

/// <summary>Something that must be true of a run on a tick for an anchor to roll on it (design §4).</summary>
public abstract record AnchorPrecondition;

/// <summary>
/// Every one of <paramref name="Characters"/> is at <paramref name="Place"/> when the anchor is considered: their company
/// stands there, either about to choose its way on, or at the end of the day. A company that only passed through earlier
/// in the day is no longer there.
/// </summary>
public sealed record CharactersAtPlace(IReadOnlyList<string> Characters, string Place) : AnchorPrecondition;

/// <summary>
/// The tick's date is on or after <paramref name="From"/> and on or before <paramref name="To"/>. A missing end leaves
/// the window open on that side.
/// </summary>
public sealed record DateWindow(CalendarDate? From, CalendarDate? To) : AnchorPrecondition;

/// <summary>The anchor <paramref name="Anchor"/> has fired, on this tick or before it.</summary>
public sealed record AnchorFired(string Anchor) : AnchorPrecondition;

/// <summary>
/// The anchor <paramref name="Anchor"/> has not fired so far: it has not rolled yet, or it rolled and did not fire.
/// </summary>
public sealed record AnchorNotFired(string Anchor) : AnchorPrecondition;

/// <summary>
/// A battle is being fought at <paramref name="Place"/> (design §9): one is going on there, or a round was fought there
/// on this tick, even if that round ended it. A siege is a battle too.
/// </summary>
public sealed record BattleAt(string Place) : AnchorPrecondition;

/// <summary>
/// The owner of <paramref name="Owner"/>'s place passes it. Captures are settled after the anchors roll, so an anchor
/// waiting on a place's capture rolls the day after it.
/// </summary>
public sealed record PlaceOwned(OwnerTest Owner) : AnchorPrecondition;

/// <summary>
/// <paramref name="Faction"/> is on <paramref name="Side"/> (design §5): a declared side or neutral, as its dispositions
/// have put it so far. At the end of the day, an anchor sees a change of side an anchor before it brought about that day.
/// </summary>
public sealed record FactionOnSide(string Faction, Side Side) : AnchorPrecondition;

/// <summary>
/// <paramref name="First"/> and <paramref name="Second"/>, two different declared sides, are hostile to each other if
/// <paramref name="Hostile"/>, or not hostile if not, as hostility stands when the anchor is considered: an anchor later in
/// the list sees a change of hostility an earlier one brought about (spec "Sides and hostility").
/// </summary>
public sealed record SidesHostile(Side First, Side Second, bool Hostile) : AnchorPrecondition;

/// <summary>
/// The army <paramref name="Army"/> stands at <paramref name="Place"/>: it is in the run, not on a route. An army that
/// has routed, been destroyed or been removed is nowhere, and one an anchor has yet to add is not there yet.
/// </summary>
public sealed record ArmyAt(string Army, string Place) : AnchorPrecondition;
