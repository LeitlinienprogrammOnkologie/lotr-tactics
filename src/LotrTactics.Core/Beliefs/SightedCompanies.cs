namespace LotrTactics.Core.Beliefs;

/// <summary>Which factions sighted each company on the day, for who knows what it did. A run keeps one, with its lists, from day to day.</summary>
internal sealed class SightedCompanies
{
    private readonly Dictionary<string, List<string>> _factions = new(StringComparer.Ordinal);
    private List<Sighting> _sightings = [];

    /// <summary>Takes <paramref name="sightings"/> as the day's, in place of those before.</summary>
    public void Take(List<Sighting> sightings)
    {
        foreach (var past in _sightings)
        {
            _factions[past.Company].Clear();
        }

        _sightings = sightings;
        foreach (var sighting in sightings)
        {
            if (!_factions.TryGetValue(sighting.Company, out var factions))
            {
                _factions.Add(sighting.Company, factions = []);
            }

            factions.Add(sighting.Faction);
        }
    }

    /// <summary>The factions that sighted <paramref name="company"/>, one for each of its sightings.</summary>
    public IReadOnlyList<string> FactionsThatSaw(string company) => _factions.TryGetValue(company, out var factions) ? factions : [];
}
