namespace LotrTactics.Core.Maps;

/// <summary>
/// What it costs at least to get to one place on a map, the destination, from each place on it, along the map's routes: the
/// travel days (<see cref="Map.DaysTo(string, decimal)"/>), or what the routes cost someone who weighs them in their own way
/// (<see cref="CostsFromPlaces"/>).
/// </summary>
internal readonly struct CostsToPlace
{
    /// <summary>Marks a place in the costs from which the destination cannot be reached. No cost is below 0.</summary>
    internal const decimal Unreachable = -1;

    private readonly decimal[] _costs;
    private readonly CostsFromPlaces? _ways;
    private readonly decimal _times;

    /// <param name="costs">Holds the cost from each place, in the map's order, or <see cref="Unreachable"/>.</param>
    /// <param name="times">What every cost in <paramref name="costs"/> is multiplied by.</param>
    internal CostsToPlace(decimal[] costs, decimal times = 1)
    {
        _costs = costs;
        _times = times;
    }

    /// <param name="ways">Finds the cost from each place as it is asked for.</param>
    internal CostsToPlace(CostsFromPlaces ways)
    {
        _costs = [];
        _ways = ways;
        _times = 1;
    }

    /// <summary>What getting to the destination from the place with the index <paramref name="place"/> costs, or null if no way joins them.</summary>
    public decimal? From(int place)
    {
        decimal cost = _ways is null ? _costs[place] : _ways.From(place);
        return cost < 0 ? null : _times == 1 ? cost : cost * _times;
    }
}

/// <summary>Finds what it costs to get to one place, the destination, from each place on a map, as it is asked for.</summary>
internal abstract class CostsFromPlaces
{
    /// <summary>
    /// What getting to the destination from the place with the index <paramref name="place"/> costs, or
    /// <see cref="CostsToPlace.Unreachable"/> if no way joins them.
    /// </summary>
    public abstract decimal From(int place);
}
