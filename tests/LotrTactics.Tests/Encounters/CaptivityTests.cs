using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using static LotrTactics.Tests.Encounters.EncounterTests;

namespace LotrTactics.Tests.Encounters;

/// <summary>
/// Subdued characters travel with the company that took them, and only active characters act (design §5). At the end of
/// each day after the one they were taken on, a subdued character makes an escape contest of their stealth against their
/// captors' best perception. Getting away, they are active again, in a company of their own where their captors stand.
/// A company with no active characters stops where it is.
/// </summary>
public class CaptivityTests
{
    /// <summary>
    /// The rider (perception 5) spots the walkers by the friend's poor stealth (0.881) and takes the walker nearly always
    /// (0.978). The friend, as good a fighter as the rider, may get away or not; it doesn't matter to the walker.
    /// </summary>
    private static string TakenAtAshford(int walkerStealth) =>
        EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: walkerStealth, Perception: 1),
            friend: new Stats(Prowess: 10, Stealth: 1, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 5));

    [Theory]
    [InlineData(10, 0.924)]
    [InlineData(3, 0.269)]
    public void ASubduedCharacterMakesADailyEscapeContestOfTheirStealthAgainstTheirCaptorsBestPerception(int stealth, double chance)
    {
        var scenario = EncounterScenario.Load(TakenAtAshford(stealth));
        int taken = 0, escaped = 0;

        for (ulong seed = 1; seed <= 2000; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.StateOf("walker") != CharacterState.Subdued)
            {
                continue;
            }

            taken++;
            run.SimulateTick();
            escaped += run.StateOf("walker") == CharacterState.Active ? 1 : 0;
        }

        Assert.True(taken > 1500, $"The walker was taken in only {taken} of 2000 runs.");
        Assert.Equal(chance, escaped / (double)taken, tolerance: 0.03);
    }

    [Fact]
    public void AnEscaperGetsAwayIntoACompanyOfTheirOwnWhereTheirCaptorsStand()
    {
        var scenario = EncounterScenario.Load(TakenAtAshford(walkerStealth: 10));
        int checkedRuns = 0;

        for (ulong seed = 1; seed <= 30; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            bool taken = run.StateOf("walker") == CharacterState.Subdued;
            run.SimulateTick();
            if (!taken || run.StateOf("walker") != CharacterState.Active || run.StateOf("rider") != CharacterState.Active)
            {
                continue;
            }

            checkedRuns++;
            Assert.Equal(
                new StateChange(1, "walker", CharacterState.Subdued, CharacterState.Active, By: "riders"),
                Assert.Single(run.StateChanges, c => c is { Character: "walker", Tick: 1 }));
            var walker = Assert.Single(run.Companies, c => c.Members.Contains("walker"));
            Assert.Equal(("walker", "The walker", new AtPlace("ashford")), (walker.Id, walker.Name, walker.Position));
            Assert.Equal(["walker"], walker.Members);
            Assert.DoesNotContain("walker", Company(run, "riders").Members);
            Assert.Equal(
                "24 September 3018: The walker gets away from The riders. [travellers, hunters]",
                Known(Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("The walker gets away", StringComparison.Ordinal))));
        }

        Assert.True(checkedRuns >= 15, $"Only {checkedRuns} of 30 runs had the walker taken and escaping the next day.");
    }

    [Fact]
    public void APrisonersGoalsPlayNoPartInWhereTheirCaptorsGo()
    {
        // The walker comes from Coldwell, making for Ashford, and is taken on arriving at Brookend (0.967), where the
        // riders wait with no goal of their own. The sharp-eyed rider seldom lets them get away (0.011 a day).
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1),
            walkerGoes: "ashford",
            walkersAt: "coldwell",
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10),
            ridersAt: "brookend"));
        int checkedRuns = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            for (int day = 0; day < 6; day++)
            {
                run.SimulateTick();
            }

            if (run.StateChanges is not [{ Character: "walker", To: CharacterState.Subdued }])
            {
                continue;
            }

            checkedRuns++;
            var riders = Company(run, "riders");
            Assert.Equal(["rider", "walker"], riders.Members);
            Assert.Equal(new AtPlace("brookend"), riders.Position);
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("The riders set out", StringComparison.Ordinal));
        }

        Assert.True(checkedRuns >= 15, $"Only {checkedRuns} of 20 runs had the walker taken and held.");
    }

    [Fact]
    public void ACompanyWithNoActiveCharactersStopsWhereItIsUntilItsPrisonersGetAwayFreely()
    {
        // All three companies set out from Ashford for Brookend and meet on the way. The riders, well led, take the
        // walker; then, that evening, an anchor has the guard's champion take the rider (the rider, having been in one
        // encounter that day, can be in no other). The riders' company, now only the walker, has no one to act: it stops
        // part way along the road, and the next evening, with no captor left, the walker simply gets away and walks on.
        string json = EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1, Leadership: 1),
            walkerGoes: "coldwell",
            rider: new Stats(Prowess: 5, Stealth: 1, Perception: 8, Leadership: 9),
            riderGoes: "brookend",
            champion: new Stats(Prowess: 10, Stealth: 10, Perception: 10, Leadership: 10),
            guardGoes: "brookend");
        json = json.Replace("\"templates\": {", "\"templates\": {\n    \"effectSkipped\": \"{date}: part of {anchor} comes to nothing for {subject}.\",", StringComparison.Ordinal);
        var scenario = EncounterScenario.Load(Scenarios.TestScenario.WithAnchors(
            json,
            """
            {
              "id": "rescue", "name": "the rescue", "probability": 1,
              "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018", "to": "23 September 3018" } ],
              "effects": [ { "kind": "changeState", "character": "rider", "state": "subdued", "byCompanyOf": "champion" } ],
              "template": "{date}: the champion takes the rider."
            }
            """));
        var partWay = new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 1);
        int checkedRuns = 0;

        for (ulong seed = 1; seed <= 30; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.StateChanges is not [{ Character: "walker", To: CharacterState.Subdued }, { Character: "rider", To: CharacterState.Subdued }])
            {
                continue;
            }

            Assert.Equal(["walker"], Company(run, "riders").Members);
            Assert.Equal(partWay, Company(run, "riders").Position);
            Assert.Equal(["champion", "rider"], Company(run, "guard").Members);

            run.SimulateTick();
            if (run.StateOf("rider") != CharacterState.Subdued)
            {
                continue; // the rider got away from the guard too (0.011)
            }

            checkedRuns++;
            Assert.Equal(CharacterState.Active, run.StateOf("walker"));
            Assert.Equal(partWay, Company(run, "walker").Position);
            Assert.Equal(new AtPlace("brookend"), Company(run, "guard").Position);
            Assert.Equal(
                ["24 September 3018: The guard arrive at Brookend. [travellers]", "24 September 3018: The walker gets away from The riders. [travellers]"],
                run.Chronicle.Entries.Where(e => e.Tick == 1).Select(Known));

            run.SimulateTick();
            Assert.Contains("25 September 3018: The walker arrive at Brookend.", run.Chronicle.Entries.Select(e => e.Text));
        }

        Assert.True(checkedRuns >= 15, $"Only {checkedRuns} of 30 runs went as the test needs.");
    }

    [Fact]
    public void ASubduedCharacterCarriedToAPlaceHasNotReachedIt()
    {
        // The riders take the walker on the road to Coldwell, both making for it, and carry them there on the third day.
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1),
            walkerGoes: "coldwell",
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10),
            riderGoes: "coldwell",
            ends: """{ "kind": "reaches", "id": "reached", "character": "walker", "place": "coldwell", "template": "{date}: {character} reaches {place}." },"""));
        int checkedRuns = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            for (int day = 0; day < 5; day++)
            {
                run.SimulateTick();
            }

            if (run.StateChanges is not [{ Character: "walker", To: CharacterState.Subdued }])
            {
                continue;
            }

            checkedRuns++;
            Assert.False(run.IsOver);
            Assert.Equal(new AtPlace("coldwell"), Company(run, "riders").Position);
            Assert.Contains("walker", Company(run, "riders").Members);
        }

        Assert.True(checkedRuns >= 15, $"Only {checkedRuns} of 20 runs had the walker taken and held.");
    }

    private static Company Company(Run run, string id) => Assert.Single(run.Companies, c => c.Id == id);
}
