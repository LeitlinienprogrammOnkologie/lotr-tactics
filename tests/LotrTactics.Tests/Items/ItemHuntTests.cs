using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Decisions;

namespace LotrTactics.Tests.Items;

/// <summary>
/// A hunt goal that targets an item (design §7) follows whoever the hunter's faction believes holds it, through that
/// faction's beliefs about where they are (ADR-0002), never the item's true holder. Once the faction believes one of its
/// own holds the item, the hunt is over. The scenarios are <see cref="ItemHuntScenario"/>s on
/// <see cref="HuntScenario.Map"/>, with the riders starting at Southmoor.
/// </summary>
public class ItemHuntTests
{
    [Theory]
    [InlineData("eastmoor", "eastmoor")]   // the watch keeps a fresh sighting of the walker at Eastmoor
    [InlineData("northmoor", null)]        // nobody sees the walker, so the riders search
    public void AnItemHuntFollowsTheBelievedHolderJustAsAHuntForThatCharacterWould(string walkerAt, string? watchAt)
    {
        string hunt = HuntScenario.Json(walkerAt: walkerAt, walkerStealth: 1, watchAt: watchAt);
        var huntingTheWalker = HuntScenario.Load(hunt);
        var huntingTheTrinket = ItemHuntScenario.Load(ItemHuntScenario.Json(hunt));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            Assert.Equal(
                Run.Complete(huntingTheWalker, seed).Chronicle.Entries,
                Run.Complete(huntingTheTrinket, seed).Chronicle.Entries);
        }
    }

    [Fact]
    public void TheHuntFollowsWhoTheFactionBelievesHoldsTheItemNotWhoTrulyHoldsIt()
    {
        // The walker truly holds the trinket, unseen at Eastmoor. The hunters believe the decoy holds it, and the watch
        // keeps a fresh sighting of the decoy at Northmoor.
        var scenario = ItemHuntScenario.Load(ItemHuntScenario.Json(
            HuntScenario.Json(walkerAt: "eastmoor", watchAt: "northmoor"), believedHolder: "decoy", decoyAt: "northmoor"));
        int sighted = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.Step();
            if (run.BeliefsOf(HuntScenario.Hunters).WhereIs("decoy")?.Tick != 0)
            {
                continue;
            }

            sighted++;
            Step(run, times: 9);

            Assert.Equal(
                [
                    "The riders set out from Southmoor for Southfield.",
                    "The riders set out from Southfield for the Crossroads.",
                    "The riders set out from the Crossroads for Northfield.",
                    "The riders set out from Northfield for Northmoor.",
                ],
                RiderDepartures(run));
            Assert.Equal(new AtPlace("northmoor"), Riders(run).Position);
            Assert.Equal("walker", run.HolderOf("trinket"));
        }

        Assert.True(sighted >= 15, $"The watch sighted the decoy on the first day in only {sighted} of 20 seeds.");
    }

    [Fact]
    public void WhileTheFactionBelievesOneOfItsOwnHoldsTheItemItsHuntersStayWhereTheyAre()
    {
        // The watcher, one of the hunters, holds the trinket, and the watch keeps a fresh sighting of the walker at
        // Eastmoor. Hunting the walker, the riders would ride there.
        var scenario = ItemHuntScenario.Load(ItemHuntScenario.Json(
            HuntScenario.Json(walkerAt: "eastmoor", walkerStealth: 1, watchAt: "eastmoor"), holder: "watcher", believedHolder: null));

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.Empty(RiderDepartures(run));
            Assert.Equal(new AtPlace("southmoor"), Riders(run).Position);
        }
    }

    /// <summary>The riders' departures so far, without their dates.</summary>
    private static List<string> RiderDepartures(Run run) =>
        run.Chronicle.Entries
            .Select(e => e.Text[(e.Text.IndexOf(": ", StringComparison.Ordinal) + 2)..])
            .Where(text => text.StartsWith("The riders set out", StringComparison.Ordinal))
            .ToList();

    private static Company Riders(Run run) => Assert.Single(run.Companies, c => c.Id == "riders");

    private static void Step(Run run, int times)
    {
        for (int i = 0; i < times; i++)
        {
            run.Step();
        }
    }
}
