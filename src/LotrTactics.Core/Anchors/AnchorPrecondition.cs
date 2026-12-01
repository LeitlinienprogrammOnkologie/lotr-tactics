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
/// <paramref name="Place"/> is owned by <paramref name="Faction"/>, or by a faction on <paramref name="Side"/>; exactly
/// one of the two is given. A place no one owns is owned by no side. Captures are settled after the anchors roll, so an
/// anchor waiting on a place's capture rolls the day after it.
/// </summary>
/// <param name="Faction">The id of the faction that must own the place, or null if <paramref name="Side"/> says instead.</param>
/// <param name="Side">The side whose factions own the place, or null if <paramref name="Faction"/> says instead.</param>
public sealed record PlaceOwned(string Place, string? Faction, Side? Side) : AnchorPrecondition;

/// <summary>
/// The army <paramref name="Army"/> stands at <paramref name="Place"/>: it is in the run, not on a route. An army that
/// has routed, been destroyed or been removed is nowhere, and one an anchor has yet to add is not there yet.
/// </summary>
public sealed record ArmyAt(string Army, string Place) : AnchorPrecondition;
