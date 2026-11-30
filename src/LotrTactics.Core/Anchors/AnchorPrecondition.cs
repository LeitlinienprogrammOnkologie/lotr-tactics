using LotrTactics.Core.Calendars;

namespace LotrTactics.Core.Anchors;

/// <summary>Something that must be true of a run on a tick for an anchor to roll on it (design §4).</summary>
public abstract record AnchorPrecondition;

/// <summary>
/// Every one of <paramref name="Characters"/> is at <paramref name="Place"/>: their company is there at the end of the
/// tick, or arrived there during it.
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
