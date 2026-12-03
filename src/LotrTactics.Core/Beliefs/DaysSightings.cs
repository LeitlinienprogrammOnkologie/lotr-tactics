namespace LotrTactics.Core.Beliefs;

/// <summary>What one day's detection brought, each list in the order the sightings were made (<see cref="Detection.OneTick"/>).</summary>
/// <param name="Searches">The companies that companies sighted.</param>
/// <param name="ByArmies">The companies that armies sighted.</param>
/// <param name="OfArmies">The armies that companies and armies sighted.</param>
/// <param name="Detections">Which company spotted which, each once for all the sightings it gave. Only these can lead to an encounter (design §9).</param>
internal sealed record DaysSightings(List<Sighting> Searches, List<Sighting> ByArmies, List<ArmySighting> OfArmies, List<CompanyDetected> Detections);

/// <summary>The company <paramref name="Searcher"/> spotted the company <paramref name="Spotted"/>, both by id.</summary>
/// <param name="SearcherAt">The index of the searcher among the companies as they stood then.</param>
/// <param name="SpottedAt">The index of the company it spotted.</param>
internal readonly record struct CompanyDetected(string Searcher, string Spotted, int SearcherAt, int SpottedAt)
{
    /// <summary>Whether the two companies spotted each other, <paramref name="other"/> being the other's detection.</summary>
    public bool IsMutualWith(in CompanyDetected other) => SearcherAt == other.SpottedAt && SpottedAt == other.SearcherAt;
}
