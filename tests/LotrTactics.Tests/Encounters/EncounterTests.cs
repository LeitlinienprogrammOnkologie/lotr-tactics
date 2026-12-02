using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.Encounters;

/// <summary>
/// When a company spots a company of the other side that it wants to take on, such as one it hunts, it falls upon it: an
/// encounter (design §9). Each active character
/// of the spotted company makes a prowess contest against the best prowess of the company that spotted it, with the
/// difference in the two companies' best leadership, halved, as a bonus. Winning it, they escape. Losing it, a second
/// contest of the enemy's prowess against theirs decides whether they are overpowered and taken (subdued) or fight on
/// until they are killed. The scenarios are <see cref="EncounterScenario"/>s, everyone at Ashford.
/// </summary>
public class EncounterTests
{

    [Fact]
    public void AnOutmatchedQuarryIsSubduedAndTakenAlongByTheCompanyThatSpottedIt()
    {
        // The rider spots the walker nearly always (0.989), and the walker is nearly always taken (0.978).
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1), rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10)));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            Assert.Equal(CharacterState.Subdued, run.StateOf("walker"));
            Assert.Equal(CharacterState.Active, run.StateOf("rider"));
            Assert.DoesNotContain(run.Companies, c => c.Id == "walkers");
            Assert.Equal(["rider", "walker"], Company(run, "riders").Members);
            Assert.Equal([new StateChange(0, "walker", CharacterState.Active, CharacterState.Subdued, By: "riders")], run.StateChanges);
            Assert.Equal(
                [
                    "23 September 3018: The riders spot The walkers at Ashford. [hunters]",
                    "23 September 3018: The riders fall upon The walkers at Ashford. [travellers, hunters]",
                    "23 September 3018: The walker is taken by The riders. [travellers, hunters]",
                ],
                run.Chronicle.Entries.Skip(1).Select(Known));
        }
    }

    [Fact]
    public void AQuarryWhoOutfightsTheHuntersEscapesAndTravelsOnAsBefore()
    {
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 10, Stealth: 1, Perception: 1), rider: new Stats(Prowess: 1, Stealth: 10, Perception: 10)));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            Assert.Equal(CharacterState.Active, run.StateOf("walker"));
            Assert.Equal(["walker"], Company(run, "walkers").Members);
            Assert.Equal(["rider"], Company(run, "riders").Members);
            Assert.Empty(run.StateChanges);
            Assert.Equal("23 September 3018: The riders fall upon The walkers at Ashford. [travellers, hunters]", Known(run.Chronicle.Entries[^1]));
        }
    }

    [Fact]
    public void AHuntedCompanyThatSpotsItsHuntersOnlyLearnsWhereTheyAreAndDoesNotFallUponThem()
    {
        // The walker spots the rider nearly always (0.989), and the rider, who hunts the walker, nearly never spots the
        // walker (0.011). The walker hunts no one, so spotting the rider only tells the travellers where the riders are.
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 10, Perception: 10), rider: new Stats(Prowess: 10, Stealth: 1, Perception: 1)));
        int spotted = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            bool ridersSpotted = run.Chronicle.Entries.Any(e => e.Text.Contains("The riders spot The walkers", StringComparison.Ordinal));
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("The walkers fall upon", StringComparison.Ordinal));
            if (!ridersSpotted)
            {
                Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("fall upon", StringComparison.Ordinal));
                Assert.Empty(run.StateChanges);
            }

            if (run.Chronicle.Entries.Any(e => e.Text == "23 September 3018: The walkers spot The riders at Ashford."))
            {
                spotted++;
                Assert.Equal(new AtPlace("ashford"), run.BeliefsOf(EncounterScenario.Travellers).WhereIs("rider")?.Position);
            }
        }

        Assert.True(spotted >= 15, $"The walkers spotted the riders in {spotted} of 20 runs.");
    }

    [Fact]
    public void ACompanyThatSpotsAnEnemyItHasNoReasonToFallUponPassesItBy()
    {
        // The rider spots the walker nearly always (0.989) and would take them nearly always, but hunts no one.
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1), rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10), riderHunts: null));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTicks(3);

            Assert.Contains(run.Chronicle.Entries, e => e.Text.Contains("The riders spot The walkers", StringComparison.Ordinal));
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("fall upon", StringComparison.Ordinal));
            Assert.Empty(run.StateChanges);
        }
    }

    [Theory]
    [InlineData("walker", true)]    // the hunters believe the walker holds it, and the walker is in the company they spot
    [InlineData("champion", false)] // they believe the champion, standing guard elsewhere, holds it
    [InlineData("rider", false)]    // they believe the rider holds it, so their hunt for it is over
    public void ACompanyHuntingAnItemFallsUponTheCompanyItBelievesHoldsIt(string believedHolder, bool fallsUpon)
    {
        // The walker truly holds the trinket. The rider spots the walker nearly always (0.989).
        string json = Items.ItemScenario.WithItems(
            EncounterScenario.Json(
                walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1),
                rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10),
                riderHunts: EncounterScenario.TheTrinket,
                champion: new Stats(),
                guardAt: "coldwell"),
            Items.ItemScenario.Item("trinket", "walker"));
        var scenario = EncounterScenario.Load(Items.HolderBeliefTests.WithHolderBelief(json, EncounterScenario.Hunters, "trinket", believedHolder));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (!run.Chronicle.Entries.Any(e => e.Text.Contains("The riders spot The walkers", StringComparison.Ordinal)))
            {
                continue;
            }

            Assert.Equal(fallsUpon, run.Chronicle.Entries.Any(e => e.Text == "23 September 3018: The riders fall upon The walkers at Ashford."));
        }
    }

    [Fact]
    public void HuntersWhoSeeTheirQuarryFromAfarFallUponItOnlyOnceTheyMeet()
    {
        // The rider waits at Brookend and sees a day along the roads from it. The walker sets out from Ashford for
        // Brookend, a day and a half away, so at the end of the first day the rider sees them half a day off, and only
        // on the second, when the walker comes to Brookend, does the rider fall upon them.
        string json = EncounterScenario.Json(
                walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1),
                walkerGoes: "brookend",
                rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10),
                ridersAt: "brookend")
            .Replace("\"endConditions\": [", "\"detection\": { \"reach\": 1 },\n  \"endConditions\": [", StringComparison.Ordinal);
        var scenario = EncounterScenario.Load(json);
        int seenFromAfar = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("fall upon", StringComparison.Ordinal));
            Assert.Empty(run.StateChanges);
            if (run.BeliefsOf(EncounterScenario.Hunters).WhereIs("walker")?.Position is OnRoute)
            {
                seenFromAfar++;
            }

            run.SimulateTick();
            if (run.Chronicle.Entries.Any(e => e.Text.Contains("The riders spot The walkers at Brookend", StringComparison.Ordinal)))
            {
                Assert.Contains(run.Chronicle.Entries, e => e.Text == "24 September 3018: The riders fall upon The walkers at Brookend.");
            }
        }

        Assert.True(seenFromAfar >= 15, $"The rider saw the walker from afar in {seenFromAfar} of 20 runs.");
    }

    [Fact]
    public void ACharacterTakesPartInAtMostOneEncounterADay()
    {
        // Everyone is at Ashford and everyone spots everyone (0.989). The riders hunt the walker, and the guard's
        // champion hunts the rider. The riders fall upon the walkers first; the rider, having taken part in that
        // encounter, is in no other that day, so the guard falls upon the riders only from the next day.
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Stealth: 1, Perception: 10),
            rider: new Stats(Stealth: 1, Perception: 10),
            champion: new Stats(Stealth: 1, Perception: 10),
            championHunts: EncounterScenario.TheRider));
        int both = 0;

        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTicks(2);

            var firstDay = run.Chronicle.Entries.Where(e => e.Tick == 0 && e.Text.Contains("fall upon", StringComparison.Ordinal)).ToList();
            Assert.True(firstDay.Count <= 1, $"Seed {seed}: {string.Join(" / ", firstDay.Select(e => e.Text))}");
            if (firstDay.Any(e => e.Text.StartsWith("23 September 3018: The riders fall upon The walkers", StringComparison.Ordinal))
                && run.Chronicle.Entries.Any(e => e.Tick == 1 && e.Text.Contains("The guard fall upon The riders", StringComparison.Ordinal)))
            {
                both++;
            }
        }

        Assert.True(both >= 10, $"The guard fell upon the riders the day after in {both} of 40 runs.");
    }

    [Fact]
    public void AKilledCharacterLeavesTheirCompanyForGoodWhileTheRestOfItTravelsOn()
    {
        // In an even contest the walker is killed one time in four. The friend, a far better fighter, gets away.
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Stealth: 1, Perception: 1),
            friend: new Stats(Prowess: 10, Perception: 1),
            rider: new Stats(Stealth: 10, Perception: 10)));
        int killed = 0;

        for (ulong seed = 1; seed <= 40; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            if (run.StateOf("walker") != CharacterState.Killed)
            {
                continue;
            }

            killed++;
            Assert.Equal(
                new StateChange(0, "walker", CharacterState.Active, CharacterState.Killed, By: "riders", Permanent: true),
                Assert.Single(run.StateChanges, c => c.Character == "walker"));
            Assert.DoesNotContain(run.Companies, c => c.Members.Contains("walker"));
            Assert.Contains("23 September 3018: The walker is killed by The riders. [travellers, hunters]", run.Chronicle.Entries.Select(Known));

            for (int day = 0; day < 10; day++)
            {
                run.SimulateTick();
            }

            Assert.Equal(CharacterState.Killed, run.StateOf("walker"));
            Assert.Single(run.StateChanges, c => c.Character == "walker");
            Assert.DoesNotContain(run.Companies, c => c.Members.Contains("walker"));
        }

        Assert.InRange(killed, 4, 20);
    }

    [Theory]
    [InlineData(5, 5, 5, 5, 0.5, 0.25, 0.25)]
    [InlineData(3, 5, 5, 5, 0.269, 0.534, 0.197)]   // two points down: escapes at 1/(1+e), and loses the second contest as often
    [InlineData(7, 5, 5, 5, 0.731, 0.072, 0.197)]
    [InlineData(5, 5, 9, 5, 0.731, 0.072, 0.197)]   // four points of leadership are worth two of prowess
    [InlineData(5, 5, 5, 9, 0.269, 0.534, 0.197)]
    public void EachCharacterEscapesIsSubduedOrIsKilledWithTheOddsOfTheirProwessContestsAndLeadershipBonus(
        int prowess, int enemyProwess, int leadership, int enemyLeadership, double escapes, double subdued, double killed)
    {
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: prowess, Stealth: 1, Perception: 1, Leadership: leadership),
            rider: new Stats(Prowess: enemyProwess, Stealth: 10, Perception: 10, Leadership: enemyLeadership)));
        const int Seeds = 2000;
        var outcomes = new Dictionary<CharacterState, int>();

        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            var state = run.StateOf("walker");
            outcomes[state] = outcomes.GetValueOrDefault(state) + 1;
        }

        Assert.Equal(escapes, outcomes.GetValueOrDefault(CharacterState.Active) / (double)Seeds, tolerance: 0.03);
        Assert.Equal(subdued, outcomes.GetValueOrDefault(CharacterState.Subdued) / (double)Seeds, tolerance: 0.03);
        Assert.Equal(killed, outcomes.GetValueOrDefault(CharacterState.Killed) / (double)Seeds, tolerance: 0.03);
    }

    [Fact]
    public void TheBestLeaderInACompanyLendsTheBonusToEveryoneInIt()
    {
        // The friend's leadership of 9 against the rider's 5 gives the walker two points: escaping at 0.731, where
        // the walker's own leadership of 1 would give 0.269.
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 5, Stealth: 1, Perception: 1, Leadership: 1),
            friend: new Stats(Prowess: 10, Stealth: 10, Perception: 1, Leadership: 9),
            rider: new Stats(Prowess: 5, Stealth: 10, Perception: 10, Leadership: 5)));
        const int Seeds = 2000;
        int escaped = 0;

        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            escaped += run.StateOf("walker") == CharacterState.Active ? 1 : 0;
        }

        Assert.Equal(0.731, escaped / (double)Seeds, tolerance: 0.03);
    }

    [Theory]
    [InlineData(0, -100)]
    [InlineData(100, 0)]
    [InlineData(100, 100)]
    [InlineData(-100, -100)]
    public void CompaniesThatAreNotOnOppositeSidesNeverMeetInAnEncounter(int travellers, int hunters)
    {
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 10), rider: new Stats(Prowess: 10, Stealth: 1, Perception: 10),
            travellersDisposition: travellers, huntersDisposition: hunters));

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = Run.Start(scenario, seed);
            for (int day = 0; day < 5; day++)
            {
                run.SimulateTick();
            }

            Assert.Contains(run.Chronicle.Entries, e => e.Text.Contains(" spot ", StringComparison.Ordinal));
            Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("fall upon", StringComparison.Ordinal));
            Assert.Empty(run.StateChanges);
        }
    }

    [Fact]
    public void CompaniesThatSpotEachOtherOnARouteFallUponEachOtherThereAndBothAreAtRisk()
    {
        // Both set out for Brookend, each hunting the other, and nearly always (0.989) spot each other on the way. They
        // are evenly matched. The walkers come first in the scenario, so they search first, and the entry names them as
        // the ones who fell upon the others, unless they failed to spot the riders.
        var scenario = EncounterScenario.Load(EncounterScenario.Json(
            walker: new Stats(Stealth: 1, Perception: 10),
            walkerGoes: "brookend",
            walkerHunts: EncounterScenario.TheRider,
            rider: new Stats(Stealth: 1, Perception: 10),
            riderGoes: "brookend"));
        var walkerOutcomes = new HashSet<CharacterState>();
        var riderOutcomes = new HashSet<CharacterState>();

        for (ulong seed = 1; seed <= 60; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            bool walkersSpotted = run.Chronicle.Entries.Any(e => e.Text.Contains("The walkers spot The riders", StringComparison.Ordinal));
            bool ridersSpotted = run.Chronicle.Entries.Any(e => e.Text.Contains("The riders spot The walkers", StringComparison.Ordinal));
            var encounter = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("fall upon", StringComparison.Ordinal));
            Assert.Equal(
                walkersSpotted
                    ? "23 September 3018: The walkers fall upon The riders between Ashford and Brookend."
                    : "23 September 3018: The riders fall upon The walkers between Ashford and Brookend.",
                encounter.Text);
            Assert.True(ridersSpotted || run.StateOf("walker") == CharacterState.Active);
            Assert.True(walkersSpotted || run.StateOf("rider") == CharacterState.Active);
            walkerOutcomes.Add(run.StateOf("walker"));
            riderOutcomes.Add(run.StateOf("rider"));
            Assert.All(
                run.StateChanges,
                change => Assert.Equal(change.Character == "walker" ? "riders" : "walkers", change.By));
        }

        CharacterState[] all = [CharacterState.Active, CharacterState.Subdued, CharacterState.Killed];
        Assert.Equal(all, walkerOutcomes.Order());
        Assert.Equal(all, riderOutcomes.Order());
    }

    [Fact]
    public void TheSameSeedAlwaysReproducesTheSameEncountersChangesOfStateAndEscapes()
    {
        // Evenly matched travellers and a rider all make for Coldwell together, so they meet again and again.
        var scenario = EncounterScenario.Load(EncounterScenario.Json(friend: new Stats(), walkerGoes: "coldwell", riderGoes: "coldwell"));
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (ulong seed = 1; seed <= 40; seed++)
        {
            var first = Run.Complete(scenario, seed);
            var second = Run.Complete(scenario, seed);

            Assert.Equal(first.Chronicle.Entries, second.Chronicle.Entries);
            Assert.Equal(first.StateChanges, second.StateChanges);
            Assert.Equal(first.Companies, second.Companies, (a, b) => a.Id == b.Id && a.Members.SequenceEqual(b.Members) && a.Position == b.Position);
            foreach (var entry in first.Chronicle.Entries)
            {
                seen.UnionWith(new[] { "fall upon", "is taken by", "is killed by", "gets away" }.Where(e => entry.Text.Contains(e, StringComparison.Ordinal)));
            }

            if (first.Chronicle.Entries.Any(e => e.Text.Contains("fall upon", StringComparison.Ordinal))
                && first.StateChanges.All(c => c.Tick > first.Chronicle.Entries.First(e => e.Text.Contains("fall upon", StringComparison.Ordinal)).Tick))
            {
                seen.Add("everyone escaped");
            }
        }

        Assert.Equal(["everyone escaped", "fall upon", "gets away", "is killed by", "is taken by"], seen.Order(StringComparer.Ordinal));
    }

    private static Company Company(Run run, string id) => Assert.Single(run.Companies, c => c.Id == id);

    /// <summary>An entry's text followed by the factions that know about it, in brackets.</summary>
    internal static string Known(ChronicleEntry entry) => $"{entry.Text} [{string.Join(", ", entry.KnownTo)}]";
}
