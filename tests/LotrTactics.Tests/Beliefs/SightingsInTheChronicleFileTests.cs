using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Beliefs;

/// <summary>
/// The settings in "detection" that decide which sightings the chronicle writes (design §16; ticket 32), as they load:
/// a bad one is a load error naming its field and why (<see cref="SightingsInTheChronicleTests"/> plays them).
/// </summary>
public class SightingsInTheChronicleFileTests
{
    [Theory]
    [InlineData("""{ "reach": 0, "newsAgainAfterDays": -1 }""", "detection.newsAgainAfterDays must be 0 or more, but is -1.")]
    [InlineData("""{ "reach": 0, "chronicled": "friends" }""", "detection.chronicled must be \"all\" or \"hostile\", but is \"friends\".")]
    [InlineData("""{ "reach": 0, "chronicled": "Hostile" }""", "detection.chronicled must be \"all\" or \"hostile\", but is \"Hostile\".")]
    [InlineData("""{ "newsAgainAfterDays": 7 }""", "missing required properties including: 'reach'")]
    public void AnInvalidSettingIsRejectedWithItsField(string detection, string error)
    {
        var problem = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(EncounterScenario.Json(detection: detection)));

        Assert.Contains(error, problem.Message, StringComparison.Ordinal);
    }
}
