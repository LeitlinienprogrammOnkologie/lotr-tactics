namespace LotrTactics.Core.Maps;

/// <summary>
/// What it costs at least to get to one place on a map, the destination, from each place on it, along the map's routes: the
/// travel days (<see cref="Map.DaysTo"/>), or what the routes cost someone who weighs them in their own way
/// (<see cref="Map.CostsTo"/>).
/// </summary>
internal readonly struct CostsToPlace
{
    /// <summary>Marks a place in the costs from which the destination cannot be reached. No cost is below 0.</summary>
    internal const decimal Unreachable = -1;

    private readonly Dictionary<string, int> _indexes;
    private readonly decimal[] _costs;
    private readonly decimal _times;

    /// <param name="indexes">The index of each place in the map's order.</param>
    /// <param name="costs">Holds the cost from each place, in the map's order, or <see cref="Unreachable"/>.</param>
    /// <param name="times">What every cost in <paramref name="costs"/> is multiplied by.</param>
    internal CostsToPlace(Dictionary<string, int> indexes, decimal[] costs, decimal times = 1)
    {
        _indexes = indexes;
        _costs = costs;
        _times = times;
    }

    /// <summary>What getting to the destination from <paramref name="place"/> costs, or null if no way joins them.</summary>
    /// <exception cref="KeyNotFoundException">The map has no place with this id.</exception>
    public decimal? From(string place) => From(_indexes[place]);

    /// <summary>What getting to the destination from the place with the index <paramref name="place"/> costs, or null if no way joins them.</summary>
    public decimal? From(int place)
    {
        decimal cost = _costs[place];
        return cost < 0 ? null : _times == 1 ? cost : cost * _times;
    }
}
