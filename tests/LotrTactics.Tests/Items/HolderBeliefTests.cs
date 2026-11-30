using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// Who holds an item is a belief (design §6): a faction knows what its own characters hold, starts out believing
/// whatever the scenario says it does, true or not, and learns of an item changing hands when it knows of the
/// transfer. The scenarios are <see cref="EncounterScenario"/>s, everyone at Ashford, with the walker holding the trinket.
/// </summary>
public class HolderBeliefTests
{
    [Fact]
    public void AFactionKnowsWhatItsOwnCharactersHoldAndLearnsOfAnItemChangingHandsWhenItKnowsOfTheTransfer()
    {
        // The rider nearly always spots and takes the walker on the first day.
        var scenario = EncounterScenario.Load(ItemScenario.WithItems(
            EncounterScenario.Json(walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1), rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10)),
            ItemScenario.Item("trinket", holder: "walker")));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            var start = run.Date;
            Assert.Equal(new HolderBelief("walker", 0, start), run.BeliefsOf(EncounterScenario.Travellers).WhoHolds("trinket"));
            Assert.Null(run.BeliefsOf(EncounterScenario.Hunters).WhoHolds("trinket"));

            run.SimulateTick();

            Assert.Equal(new HolderBelief("rider", 0, start), run.BeliefsOf(EncounterScenario.Travellers).WhoHolds("trinket"));
            Assert.Equal(new HolderBelief("rider", 0, start), run.BeliefsOf(EncounterScenario.Hunters).WhoHolds("trinket"));
        }
    }

    [Theory]
    [InlineData("walker")]
    [InlineData("friend")]
    public void AFactionStartsOutBelievingWhoHoldsAnItemIfTheScenarioSaysItDoesWhetherOrNotItIsTrue(string believedHolder)
    {
        var scenario = EncounterScenario.Load(WithHolderBelief(
            ItemScenario.WithItems(EncounterScenario.Json(friend: new Stats()), ItemScenario.Item("trinket", holder: "walker")),
            EncounterScenario.Hunters,
            item: "trinket",
            holder: believedHolder));

        var run = Run.Start(scenario, seed: 1);

        Assert.Equal(new HolderBelief(believedHolder, 0, scenario.Start), run.BeliefsOf(EncounterScenario.Hunters).WhoHolds("trinket"));
        Assert.Equal("walker", run.HolderOf("trinket"));
    }

    /// <summary>Gives <paramref name="faction"/> of an <see cref="EncounterScenario"/> a starting belief about who holds an item.</summary>
    internal static string WithHolderBelief(string json, string faction, string item, string holder) =>
        ItemScenario.Replace(
            json,
            $"{{ \"id\": \"{faction}\",",
            $$"""{ "id": "{{faction}}", "beliefs": { "holders": [ { "item": "{{item}}", "holder": "{{holder}}" } ] },""");
}
