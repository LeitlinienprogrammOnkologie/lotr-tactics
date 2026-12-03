namespace LotrTactics.Core.Beliefs;

/// <summary>What one day's detection brought, each list in the order the sightings were made (<see cref="Detection.OneTick"/>).</summary>
/// <param name="Searches">The companies that companies sighted. Only these can lead to an encounter (design §9).</param>
/// <param name="ByArmies">The companies that armies sighted.</param>
/// <param name="OfArmies">The armies that companies and armies sighted.</param>
internal sealed record DaysSightings(List<Sighting> Searches, List<Sighting> ByArmies, List<ArmySighting> OfArmies);
