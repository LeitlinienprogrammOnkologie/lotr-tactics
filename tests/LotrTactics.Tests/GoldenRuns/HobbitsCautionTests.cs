using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The hobbits' caution (design §7, ticket 11) in the milestone scenario: once their faction has seen riders, they keep
/// away from the ways it saw them on. The Black Riders' anchor is settled not to fire here, so it plants no belief, and
/// the only way the Free Peoples learn where riders are is by seeing them.
/// </summary>
public class HobbitsCautionTests
{
    private const string FreePeoples = Milestone.FreePeoples;

    private static readonly Placement[] NoWordAtCrickhollow = [new("black-riders-in-the-shire", -100, Tick: 0)];

    [Fact]
    public void WhatTheFreePeoplesSeeOfTheRidersTurnsTheHobbitsFromTheirWayInSomeRuns()
    {
        var cautious = Milestone.Scenario with { Fate = new FateRules(Budget: 1000, new PercentagePrice(CostPer10Points: 1)) };
        var heedless = cautious with
        {
            Characters = [.. cautious.Characters.Select(c => c.Caution.HunterWeight > 0 ? c with { Caution = c.Caution with { HunterWeight = 0 } } : c)],
        };
        int turned = 0;

        for (ulong seed = 1; seed <= 100; seed++)
        {
            var departures = Departures(Run.Complete(cautious, seed, NoWordAtCrickhollow));
            var heedlessDepartures = Departures(Run.Complete(heedless, seed, NoWordAtCrickhollow));
            int first = Enumerable.Range(0, departures.Count).FirstOrDefault(i => i >= heedlessDepartures.Count || departures[i] != heedlessDepartures[i], -1);
            if (first < 0)
            {
                continue;
            }

            // Where the two part, the cautious hobbits' faction holds a fresh sighting of a rider, which the heedless
            // ones ignore: nothing else tells them apart.
            turned++;
            var run = Run.Start(cautious, seed, NoWordAtCrickhollow);
            while (run.Tick < departures[first].Tick)
            {
                run.SimulateTick();
            }

            var hobbitsCaution = cautious.Character("frodo").Caution;
            Assert.Contains(
                run.BeliefsOf(FreePeoples).Characters,
                b => Milestone.Nine.Contains(b.Key) && !b.Value.IsStaleOn(run.Tick, hobbitsCaution.StaleAfter));
        }

        Assert.True(turned >= 5, $"Caution turned the hobbits from their way in {turned} of 100 runs.");
    }

    /// <summary>When and where the hobbits set out, in order.</summary>
    private static List<(int Tick, string Text)> Departures(Run run) =>
        [.. run.Chronicle.Entries
            .Where(e => e.Text.Contains("Frodo and his companions set out", StringComparison.Ordinal))
            .Select(e => (e.Tick, e.Text))];
}
