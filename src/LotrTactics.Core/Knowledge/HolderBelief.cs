using LotrTactics.Core.Calendars;

namespace LotrTactics.Core.Knowledge;

/// <summary>
/// Who a faction believes holds an item (design §6): <paramref name="Holder"/>, a character id, as the faction learned
/// on <paramref name="Tick"/>, the day <paramref name="Date"/>. Like any belief it may be stale or false.
/// </summary>
public sealed record HolderBelief(string Holder, int Tick, CalendarDate Date);
