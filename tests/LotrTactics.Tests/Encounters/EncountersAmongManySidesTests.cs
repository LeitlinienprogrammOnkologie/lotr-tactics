using LotrTactics.Core.Characters;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Encounters;

/// <summary>
/// A company falls upon only a company of a side hostile to its own (spec "What reads hostility"). The travellers stand
/// for the realm and the hunters for the allies, who are not hostile to the realm, or for the horde, which is
/// (<see cref="ThreeSides"/>).
/// </summary>
public class EncountersAmongManySidesTests
{
    [TheoryWithThreeSides]
    [InlineData("ally", false)]
    [InlineData("horde", true)]
    public void ACompanyFallsUponAHuntedCompanyOnlyIfTheirSidesAreHostile(string huntersSide, bool fallsUpon)
    {
        // The rider hunts the walker at Ashford, spots them nearly always (0.989) and nearly always takes them (0.978),
        // but only an enemy.
        string json = EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1), rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10));
        json = TestScenario.Replace(json, TestScenario.Sides, ThreeSides.Json);
        json = TestScenario.Replace(json, "\"disposition\": 100,", ThreeSides.Leaning("realm") + ",");
        json = TestScenario.Replace(json, "\"disposition\": -100,", ThreeSides.Leaning(huntersSide) + ",");
        var scenario = EncounterScenario.Load(json);

        int taken = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            taken += run.StateOf("walker") == CharacterState.Subdued ? 1 : 0;
            Assert.Equal(fallsUpon, run.Chronicle.Entries.Any(e => e.Text.Contains("fall upon", StringComparison.Ordinal)));
        }

        Assert.Equal(fallsUpon ? 20 : 0, taken);
    }
}
