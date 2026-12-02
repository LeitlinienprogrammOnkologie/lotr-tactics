namespace LotrTactics.Core.Decisions;

/// <summary>
/// Something a character strives for, from the fixed generic vocabulary of design §7, with a weight from scenario
/// data that says how much it matters next to the character's other goals.
/// </summary>
public abstract record Goal(double Weight);

/// <summary>
/// A goal tied to one place, <paramref name="Place"/>, which draws whoever strives for it there and keeps them there
/// once they arrive (design §7).
/// </summary>
public abstract record PlaceGoal(string Place, double Weight) : Goal(Weight);

/// <summary>To be at <paramref name="Place"/>.</summary>
public sealed record ReachPlaceGoal(string Place, double Weight) : PlaceGoal(Place, Weight);

/// <summary>
/// To keep <paramref name="Place"/>: to stay there, or go back to it. For now it scores actions exactly as a
/// <see cref="ReachPlaceGoal"/> does; it is the design's word for a goal that keeps its striver where it is, and an army
/// at the place stands against whoever comes only because staying there scores best and battles are fought where armies
/// stand.
/// </summary>
public sealed record HoldPlaceGoal(string Place, double Weight) : PlaceGoal(Place, Weight);

/// <summary>
/// To take <paramref name="Place"/> from the other side: to march on it and, once it is won, to stay there. It scores
/// actions as a <see cref="ReachPlaceGoal"/> does; the place is taken by the capture rule, not by the goal. So while the
/// striver's own side owns the place, as when a faction has changed side, the goal counts as holding it. A place the
/// striver's own side owns when the run starts can't be the goal of a capture, unless their sides can change against each
/// other.
/// </summary>
public sealed record CapturePlaceGoal(string Place, double Weight) : PlaceGoal(Place, Weight);

/// <summary>
/// To guard <paramref name="Place"/>: to make for it and stay there. For now it scores actions exactly as a
/// <see cref="ReachPlaceGoal"/> does; it is the design's word for a goal to defend a place.
/// </summary>
public sealed record ProtectPlaceGoal(string Place, double Weight) : PlaceGoal(Place, Weight);

/// <summary>
/// To find the character <paramref name="Character"/>, going only by what the hunter's faction believes about where
/// they are (design §6, §7, ADR-0002).
/// </summary>
/// <param name="StaleAfter">
/// How many days old a sighting can be and still be ridden for. An older one is stale, and the hunter searches around it.
/// </param>
/// <param name="SearchWidening">
/// How many travel days the search around a stale sighting reaches further out for each day it has been stale.
/// </param>
public sealed record HuntGoal(string Character, int StaleAfter, double SearchWidening, double Weight) : Goal(Weight);

/// <summary>
/// To find whoever holds <paramref name="Item"/>, going only by what the hunter's faction believes about who holds it
/// and where they are (design §6, §7, ADR-0002). It hunts the believed holder as a <see cref="HuntGoal"/> would, and
/// is over while the faction believes one of its own members holds the item.
/// </summary>
/// <param name="StaleAfter">As for a <see cref="HuntGoal"/>, for sightings of the holder.</param>
/// <param name="SearchWidening">As for a <see cref="HuntGoal"/>.</param>
public sealed record HuntItemGoal(string Item, int StaleAfter, double SearchWidening, double Weight) : Goal(Weight);

/// <summary>
/// To sway <paramref name="Faction"/> (design §7, §8): to make for wherever its leader is, as a goal to reach that place
/// would, and there to argue with them each day for the striver's side. The striver is the faction's envoy. A faction with
/// no leader can't be reached, and the goal leads nowhere; a fixed one can't be the goal of an envoy at all.
/// </summary>
public sealed record SwayFactionGoal(string Faction, double Weight) : Goal(Weight);

/// <summary>
/// To get hold of <paramref name="Item"/> (design §7). It comes from the item's lure (<see cref="Items.Lure"/>), which
/// gives it to those near the item, weighted by the pull they feel, for as long as they feel it. A companion of the holder
/// acts on it by trying to take the item. Anyone else is drawn towards where their faction believes the holder is, and
/// falls upon the holder's company if they meet on opposite sides.
/// </summary>
public sealed record AcquireItemGoal(string Item, double Weight) : Goal(Weight);
