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
/// the same route, or one at a place and the other on a route from it. Whom one at a place can see is checked once for all
/// those there, and not again until someone comes, goes or is on a route from it. Those on routes each look for the others.
/// </param>
/// <param name="AnchorsConsidered">
/// The times an anchor that had yet to roll was looked at, to see whether it was due, on each day from its first date to its
/// last: for each company that stands at a place the anchor needs one of its members at, about to choose its way, and at the
/// end of the day.
/// </param>
/// <param name="LuresWeighed">
/// The times the pull of an item's lure was worked out for a character within its range whom it could pull: for where they
/// go, and for a companion of the holder, for whether they try to take the item.
/// </param>
/// <param name="LookedThrough">
/// The companies and armies looked at to find those wanted among a run's: the one with an id, the one a character is in,
/// those at a place or near one, or the army whose leader a company has.
/// </param>
/// <param name="FactionsWorkedOut">The times the factions of a company's members who act were worked out.</param>
/// <param name="CharactersChecked">
/// The characters looked at to find those a daily rule is about: who are held captive, who are dominated, whose pools fail
/// them, who are envoys, whose hope a maker drains, who lead a faction, and who are still in play on a side.
/// </param>
/// <param name="IdsHashed">The ids turned into words of a draw's key (<see cref="Randomness.EntityKey"/>).</param>
/// <param name="RatingsWorkedOut">
/// The times the ratings a company has as one, the best or the weakest of its members', were worked out, as for a search,
/// or for whether it slips away.
/// </param>
/// <param name="SidesCompared">The times a rule asked whether two different sides are hostile to each other.</param>
/// <param name="DispositionsWorkedOut">The times a faction's dispositions were worked out anew, as when its leader pulls it.</param>
/// <param name="ChancesWorkedOut">The times the chance of a contest that a draw settles was worked out.</param>
/// <param name="BeliefsRevised">The times a faction's beliefs were made anew, with what it learned.</param>
/// <param name="PlacesChecked">The places looked at for what armies do there: whom they put at risk, whether they take it, and whether they harm a faction that cares about it.</param>
/// <param name="SidesWorkedOut">The times the side a faction's dispositions put it on was worked out.</param>
/// <param name="TurnsTaken">The turns companies took to travel, each a day. A company at rest takes none, and neither does it stand at its place for the anchors to see.</param>
/// <param name="KnowersListed">The times the factions that know of an entry of a company's or an army's movement or sighting were listed in order.</param>
/// <param name="PullsWeighed">The times it was worked out how a faction's leader pulls its dispositions, and whether that moves them.</param>
/// <param name="PlacesMeasured">The places whose travel days from where a quarry was last seen were looked at, to find how far a search for it reaches.</param>
public sealed record WorkCounts(
    long Decisions = 0,
    long PathsSearched = 0,
    long PlacesReached = 0,
    long PairsChecked = 0,
    long AnchorsConsidered = 0,
    long LuresWeighed = 0,
    long LookedThrough = 0,
    long FactionsWorkedOut = 0,
    long CharactersChecked = 0,
    long IdsHashed = 0,
    long RatingsWorkedOut = 0,
    long SidesCompared = 0,
    long DispositionsWorkedOut = 0,
    long ChancesWorkedOut = 0,
    long BeliefsRevised = 0,
    long PlacesChecked = 0,
    long SidesWorkedOut = 0,
    long TurnsTaken = 0,
    long KnowersListed = 0,
    long PullsWeighed = 0,
    long PlacesMeasured = 0);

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
    private long _factionsWorkedOut;
    private long _charactersChecked;
    private long _idsHashed;
    private long _ratingsWorkedOut;
    private long _sidesCompared;
    private long _dispositionsWorkedOut;
    private long _chancesWorkedOut;
    private long _beliefsRevised;
    private long _placesChecked;
    private long _sidesWorkedOut;
    private long _turnsTaken;
    private long _knowersListed;
    private long _pullsWeighed;
    private long _placesMeasured;

    /// <summary>The work counted so far.</summary>
    public WorkCounts Counts => new(
        _decisions, _pathsSearched, _placesReached, _pairsChecked, _anchorsConsidered, _luresWeighed, _lookedThrough,
        _factionsWorkedOut, _charactersChecked, _idsHashed, _ratingsWorkedOut, _sidesCompared, _dispositionsWorkedOut, _chancesWorkedOut,
        _beliefsRevised, _placesChecked, _sidesWorkedOut, _turnsTaken, _knowersListed, _pullsWeighed, _placesMeasured);

    /// <summary>What <paramref name="read"/> gives, without its work: reading a run is none of the run's work.</summary>
    public T Uncounted<T>(Func<T> read)
    {
        var before = Counts;
        var given = read();
        (_decisions, _pathsSearched, _placesReached, _pairsChecked, _anchorsConsidered, _luresWeighed, _lookedThrough,
            _factionsWorkedOut, _charactersChecked, _idsHashed, _ratingsWorkedOut, _sidesCompared, _dispositionsWorkedOut, _chancesWorkedOut,
            _beliefsRevised, _placesChecked, _sidesWorkedOut, _turnsTaken, _knowersListed, _pullsWeighed, _placesMeasured) = before;
        return given;
    }

    public void Decided() => _decisions++;

    public void SearchedPaths() => _pathsSearched++;

    public void ReachedPlace() => _placesReached++;

    public void CheckedPair() => _pairsChecked++;

    public void ConsideredAnchor() => _anchorsConsidered++;

    public void WeighedLure() => _luresWeighed++;

    /// <summary>Looked at one company or army, to see whether it is wanted.</summary>
    public void LookedAtOne() => _lookedThrough++;

    public void WorkedOutFactions() => _factionsWorkedOut++;

    /// <summary>Looked at one character, to see whether a daily rule is about them.</summary>
    public void CheckedCharacter() => _charactersChecked++;

    public void HashedId() => _idsHashed++;

    public void WorkedOutRatings() => _ratingsWorkedOut++;

    public void ComparedSides() => _sidesCompared++;

    public void WorkedOutDispositions() => _dispositionsWorkedOut++;

    public void WorkedOutChance() => _chancesWorkedOut++;

    public void RevisedBeliefs() => _beliefsRevised++;

    public void CheckedPlace() => _placesChecked++;

    public void WorkedOutSide() => _sidesWorkedOut++;

    public void TookTurn() => _turnsTaken++;

    public void ListedKnowers() => _knowersListed++;

    public void WeighedPull() => _pullsWeighed++;

    public void MeasuredPlace() => _placesMeasured++;
}
