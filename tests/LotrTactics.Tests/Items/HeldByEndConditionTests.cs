using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;

namespace LotrTactics.Tests.Items;

/// <summary>
/// The end condition "item held by a character of side S" (design §10, §14) ends a run once the item's holder is on that
/// side at the end of a tick. In the milestone scenario, that is how the Ring is lost to the enemy. The scenarios are
/// <see cref="EncounterScenario"/>s, everyone at Ashford, with the walker of the good side holding the trinket and the
/// rider on the evil side.
/// </summary>
public class HeldByEndConditionTests
{
    private const string LostToEvil =
        """{ "kind": "heldBy", "id": "lost", "item": "trinket", "side": "evil", "template": "{date}: {holder} now holds {item} for the enemy." },""";

    [Fact]
    public void TheRunEndsOnTheDayTheItemPassesToACharacterOfTheNamedSide()
    {
        // The rider nearly always spots and takes the walker on the first day.
        var scenario = Load(
            EncounterScenario.Json(
                walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1), rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10), ends: LostToEvil));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.Equal("lost", run.EndedBy);
            Assert.Equal(0, run.Tick);
            Assert.Equal(
                "23 September 3018: The rider now holds the trinket for the enemy. [travellers, hunters]",
                EncounterTests.Known(run.Chronicle.Entries[^1]));
        }
    }

    [Fact]
    public void WhileTheItemIsHeldOnAnotherSideTheRunGoesOn()
    {
        // The rider's faction is neutral here, so nobody fights and the walker keeps the trinket.
        var scenario = Load(EncounterScenario.Json(rider: new Stats(Perception: 10), huntersDisposition: 0, ends: LostToEvil));

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.Equal("deadline", run.EndedBy);
            Assert.Equal("walker", run.HolderOf("trinket"));
        }
    }

    [Fact]
    public void AnItemThatStartsOnTheNamedSideEndsTheRunAtTheEndOfTheFirstDay()
    {
        var scenario = Load(EncounterScenario.Json(ends: LostToEvil.Replace("\"evil\"", "\"good\"", StringComparison.Ordinal)));

        var run = Run.Complete(scenario, seed: 1);

        Assert.Equal(("lost", 0), (run.EndedBy, run.Tick));
    }

    [Theory]
    [InlineData("\"item\": \"trinket\"", "\"item\": \"bauble\"", "endConditions[0].item", "bauble")]
    [InlineData("\"side\": \"evil\"", "\"side\": \"wicked\"", "endConditions[0].side", "wicked")]
    [InlineData("for the enemy", "at {place}", "endConditions[0].template", "{place}")]
    public void AnInvalidHeldByEndConditionIsRejectedWithItsLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = ItemScenario.WithItems(EncounterScenario.Json(ends: LostToEvil), ItemScenario.Item("trinket", holder: "walker"));

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(ItemScenario.Replace(json, valid, invalid)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    private static Scenario Load(string json) => EncounterScenario.Load(ItemScenario.WithItems(json, ItemScenario.Item("trinket", holder: "walker")));
}
