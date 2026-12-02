using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Endings;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Items;

/// <summary>
/// A character whose will fails is corrupted: they switch side (design §5), and are in play for the side they switched
/// to. So they leave companions of their old side, act for their new side, and count for it in the ending rule
/// (design §10). In each scenario the walker, of the good side, holds the trinket, which drains a will of 4 by 4 a day,
/// so the walker is corrupted at the end of the first day.
/// </summary>
public class CorruptionTests
{
    private static readonly string Trinket = WillScenario.Item("trinket", holder: "walker", WillScenario.Drain(perDay: 4), WillScenario.Claim());

    [Fact]
    public void ACorruptedCharacterLeavesTheirCompanionsAndTravelsAlone()
    {
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(EncounterScenario.Json(friend: new Stats(), ridersAt: "coldwell"), Trinket), "walker", "\"will\": 4"));

        var run = Run.Start(scenario, seed: 1);
        run.SimulateTick();

        Assert.Equal((CharacterState.Corrupted, TestSides.Evil), (run.StateOf("walker"), run.SideOf("walker")));
        Assert.Equal(
            [
                ("walkers", "The walkers", "friend", new AtPlace("ashford")),
                ("riders", "The riders", "rider", new AtPlace("coldwell")),
                ("walker", "The walker", "walker", new AtPlace("ashford")),
            ],
            run.Companies.Select(c => (c.Id, c.Name, string.Join(", ", c.Members), (Position)c.Position)));
        Assert.Equal(
            [
                "23 September 3018: the will of The walker fails. [travellers]",
                "23 September 3018: The walker claims the trinket and will not give it up. [travellers]",
            ],
            run.Chronicle.Entries.Skip(1).Select(EncounterTests.Known));
    }

    [Fact]
    public void ACorruptedCharacterSearchesForAndTellsTheFactionOfTheSideTheySwitchedTo()
    {
        // Corrupted on the first evening, the sharp-eyed walker stays at Ashford beside the friend's company. From the
        // next day the walker searches it for the hunters, the faction of the side they switched to, and no longer for
        // the travellers they left.
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(
                EncounterScenario.Json(walker: new Stats(Perception: 10), friend: new Stats(Stealth: 1), ridersAt: "coldwell"),
                Trinket),
            "walker",
            "\"will\": 4"));
        int told = 0;

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTicks(2);

            var spotted = run.Chronicle.Entries.Where(e => e.Text.StartsWith("24 September 3018: The walker spot The walkers", StringComparison.Ordinal)).ToList();
            Assert.All(spotted, e => Assert.Equal([EncounterScenario.Hunters], e.KnownTo));
            if (spotted.Count > 0)
            {
                told++;
                Assert.Equal(new AtPlace("ashford"), run.BeliefsOf(EncounterScenario.Hunters).WhereIsCompany("walkers")?.Position);
            }
        }

        Assert.True(told >= 8, $"The walker told the hunters of the friend's company in {told} of 10 runs.");
    }

    [Fact]
    public void ACorruptedCharacterActsAndGoesOnTowardsTheirGoal()
    {
        // The walker sets out for Coldwell on the first day and is corrupted on the way, at its end.
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(EncounterScenario.Json(walkerGoes: "coldwell", ridersAt: "dunmere"), Trinket), "walker", "\"will\": 4"));

        var run = Run.Complete(scenario, seed: 1);

        Assert.Equal(CharacterState.Corrupted, run.StateOf("walker"));
        Assert.Contains(run.Chronicle.Entries, e => e.Text == "25 September 3018: The walkers arrive at Coldwell.");
        Assert.Equal(new AtPlace("coldwell"), run.Companies.Single(c => c.Members.Contains("walker")).Position);
    }

    [Fact]
    public void ACorruptedCharacterCountsForTheSideTheySwitchedTo()
    {
        // The rider is neutral, so nobody starts on the evil side. Once the walker is corrupted, the good side has no one
        // left and its last stand closes the same day, while the walker is on the evil side: the evil side wins.
        var scenario = EndingScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(EndingScenario.Json(huntersDisposition: 0, lengths: "\"lastStandDays\": 0,"), Trinket),
            "walker",
            "\"will\": 4"));

        var run = Run.Complete(scenario, seed: 1);

        Assert.Equal(("evil-wins", 0), (run.EndedBy, run.Tick));
        Assert.Equal("23 September 3018: the evil side wins.", run.Chronicle.Entries[^1].Text);
    }

    [Fact]
    public void ACorruptedCharacterStaysOnTheSideTheySwitchedToWhileHeldAndIsCorruptedAgainOnceTheyGetAway()
    {
        // Both factions start on the good side. Once the walker is corrupted, the rider, who outfights the walker, falls
        // upon them whenever the rider spots them (one day in two), and the walker gets away one day in two.
        var scenario = EncounterScenario.Load(WillScenario.WithPools(
            WillScenario.WithItems(EncounterScenario.Json(walker: new Stats(Prowess: 1), rider: new Stats(Prowess: 10), huntersDisposition: 100), Trinket),
            "walker",
            "\"will\": 4"));
        int escapes = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            for (int day = 0; day < 15 && !run.IsOver; day++)
            {
                run.SimulateTick();
                Assert.Equal(TestSides.Evil, run.SideOf("walker"));
            }

            foreach (var escape in run.StateChanges.Where(c => c.Character == "walker" && c.From == CharacterState.Subdued))
            {
                escapes++;
                Assert.Equal(CharacterState.Corrupted, escape.To);
                Assert.Contains(
                    run.Chronicle.Entries,
                    e => e.Tick == escape.Tick && e.Text.EndsWith(": The walker gets away from The riders.", StringComparison.Ordinal));
            }
        }

        Assert.InRange(escapes, 5, 200);
    }
}
