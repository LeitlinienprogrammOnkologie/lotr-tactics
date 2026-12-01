namespace LotrTactics.Core.Maps;

/// <summary>Where something is on the map: at a place, or between two places on a route.</summary>
public abstract record Position;

/// <summary>At <paramref name="Place"/>.</summary>
public sealed record AtPlace(string Place) : Position;

/// <summary>
/// Between places: on <paramref name="Route"/>, travelling from <paramref name="From"/> to <paramref name="To"/>,
/// with <paramref name="DaysTravelled"/> days already spent on it. A company spends the route's travel days on it; an
/// army spends them times its march pace (<see cref="Armies.Army.MarchPace"/>).
/// </summary>
public sealed record OnRoute(string Route, string From, string To, decimal DaysTravelled) : Position;
