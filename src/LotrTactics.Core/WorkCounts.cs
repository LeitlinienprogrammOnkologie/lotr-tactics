namespace LotrTactics.Core;

/// <summary>
/// The work a run has done so far to simulate its days (design §12, §15), counted as it is done. It is a pure function
/// of the scenario, the seed and Fate's inputs, as the run is, so it never depends on the machine, the clock or what
/// other runs do, and a change that makes the core faster shows as a lower count on every machine.
/// </summary>
/// <remarks>
/// Only what simulating takes counts, so reading a run, as a viewer does, adds nothing. A count says how often something
/// was done, not how long it took.
/// </remarks>
/// <param name="Decisions">
/// The times a company or an army at a place weighed what to do: to stay, or which route to take. One already where its goals
/// lead stays with nothing to weigh.
/// </param>
/// <param name="PathsSearched">
/// The searches of the map for the cheapest ways to a place, made for a character who weighs routes in their own way and
/// kept for as long as the routes are weighed as they were. How many travel days apart places are takes none: the map works
/// that out once, for every run on it (<see cref="Maps.Map"/>).
/// </param>
/// <param name="PlacesReached">The places from which those searches found the cheapest way. They go no further than they have to.</param>
/// <param name="PairsChecked">
/// The times detection checked whether one company or army stands where another can see it: for two at the same place or on
/// the same route, or one at a place and the other on a route from it. Each looks for the other, so two of them are two
/// pairs.
/// </param>
/// <param name="AnchorsConsidered">
/// The times an anchor that had yet to roll was looked at, to see whether it was due: for each company that stands at a
/// place the anchor needs someone at, about to choose its way, and at the end of each day from the anchor's first date to
/// its last.
/// </param>
/// <param name="LuresWeighed">
/// The times the pull of an item's lure was worked out for a character within its range whom it could pull: for where they
/// go, and for a companion of the holder, for whether they try to take the item.
/// </param>
/// <param name="LookedThrough">
/// The companies and armies looked at to find those wanted among a run's: the one with an id, the one a character is in,
/// those at a place or near one, or the army whose leader a company has.
/// </param>
public sealed record WorkCounts(
    long Decisions = 0,
    long PathsSearched = 0,
    long PlacesReached = 0,
    long PairsChecked = 0,
    long AnchorsConsidered = 0,
    long LuresWeighed = 0,
    long LookedThrough = 0);

/// <summary>
/// Counts a run's work as its rules do it. A run has one for as long as it lasts, and hands it to them with the context
/// they work in. It must never sit on anything runs share, such as the scenario or its map.
/// </summary>
internal sealed class WorkCounter
{
    private long _decisions;
    private long _pathsSearched;
    private long _placesReached;
    private long _pairsChecked;
    private long _anchorsConsidered;
    private long _luresWeighed;
    private long _lookedThrough;

    /// <summary>The work counted so far.</summary>
    public WorkCounts Counts => new(_decisions, _pathsSearched, _placesReached, _pairsChecked, _anchorsConsidered, _luresWeighed, _lookedThrough);

    /// <summary>What <paramref name="read"/> gives, without its work: reading a run is none of the run's work.</summary>
    public T Uncounted<T>(Func<T> read)
    {
        var before = Counts;
        var given = read();
        (_decisions, _pathsSearched, _placesReached, _pairsChecked, _anchorsConsidered, _luresWeighed, _lookedThrough) = before;
        return given;
    }

    public void Decided() => _decisions++;

    /// <param name="places">The places the search reached.</param>
    public void SearchedPaths() => _pathsSearched++;

    public void ReachedPlace() => _placesReached++;

    public void CheckedPair() => _pairsChecked++;

    public void ConsideredAnchor() => _anchorsConsidered++;

    public void WeighedLure() => _luresWeighed++;

    /// <summary>Looked at one company or army, to see whether it is wanted.</summary>
    public void LookedAtOne() => _lookedThrough++;
}
