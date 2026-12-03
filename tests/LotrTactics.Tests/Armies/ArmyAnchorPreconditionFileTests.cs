using LotrTactics.Core.Anchors;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Anchor preconditions on the war are scenario data (ADR-0005): a battle at a place, a place owned by a faction or a
/// side, and an army at a place load from the scenario file, and wrong ones are rejected, naming the field.
/// </summary>
public class ArmyAnchorPreconditionFileTests
{
    private const string Preconditions =
        """
        { "kind": "battleAt", "place": "brookend" },
        { "kind": "placeOwned", "place": "brookend", "faction": "west" },
        { "kind": "placeOwned", "place": "coldwell", "side": "evil" },
        { "kind": "armyAt", "army": "raiders", "place": "coldwell" }
        """;

    [Fact]
    public void PreconditionsOnBattlesOwnersAndArmiesLoadInOrder()
    {
        var anchor = Assert.Single(Load(Valid).Anchors);

        Assert.Equal(
            [
                new BattleAt("brookend"),
                new PlaceOwned(new OwnerTest("brookend", "west", null)),
                new PlaceOwned(new OwnerTest("coldwell", null, TestSides.Evil)),
                new ArmyAt("raiders", "coldwell"),
            ],
            anchor.Preconditions);
    }

    [Theory]
    [InlineData("""{ "kind": "battleAt", "place": "brookend" }""", """{ "kind": "battleAt", "place": "nowhere" }""", "anchors[0].preconditions[0].place names 'nowhere', which is not a place on the map")]
    [InlineData("""{ "kind": "placeOwned", "place": "brookend", "faction": "west" }""", """{ "kind": "placeOwned", "place": "nowhere", "faction": "west" }""", "anchors[0].preconditions[1].place names 'nowhere', which is not a place on the map")]
    [InlineData("""{ "kind": "placeOwned", "place": "brookend", "faction": "west" }""", """{ "kind": "placeOwned", "place": "brookend", "faction": "south" }""", "anchors[0].preconditions[1].faction names 'south'")]
    [InlineData("""{ "kind": "placeOwned", "place": "brookend", "faction": "west" }""", """{ "kind": "placeOwned", "place": "brookend" }""", "anchors[0].preconditions[1] must name a faction or a side.")]
    [InlineData("""{ "kind": "placeOwned", "place": "brookend", "faction": "west" }""", """{ "kind": "placeOwned", "place": "brookend", "faction": "west", "side": "good" }""", "anchors[0].preconditions[1] names both a faction and a side")]
    [InlineData("""{ "kind": "placeOwned", "place": "coldwell", "side": "evil" }""", """{ "kind": "placeOwned", "place": "coldwell", "side": "dark" }""", "anchors[0].preconditions[2].side names 'dark', which is not one of the scenario's sides ('good', 'evil') or \"neutral\".")]
    [InlineData("""{ "kind": "armyAt", "army": "raiders", "place": "coldwell" }""", """{ "kind": "armyAt", "army": "riders", "place": "coldwell" }""", "anchors[0].preconditions[3].army names 'riders', which is not one of the scenario's armies.")]
    [InlineData("""{ "kind": "armyAt", "army": "raiders", "place": "coldwell" }""", """{ "kind": "armyAt", "army": "raiders", "place": "nowhere" }""", "anchors[0].preconditions[3].place names 'nowhere', which is not a place on the map")]
    public void ABadPreconditionOnTheWarFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Valid.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnArmyPreconditionMayNameAnArmyThatAnAnchorAdds()
    {
        string json = Json(armies: [Army("raiders", "east", "ashford")]).Replace(
            "\"start\": \"{date}: the run starts.\",",
            "\"start\": \"{date}: the run starts.\", \"armyAppears\": \"{date}: {army} appear at {place}.\", \"effectSkipped\": \"{date}: {anchor} passes {subject} by.\",",
            StringComparison.Ordinal);
        var scenario = Load(TestScenario.WithAnchors(
            json,
            EffectScenario.Anchor("omen", "", """{ "kind": "armyAt", "army": "reserve", "place": "coldwell" }"""),
            EffectScenario.Anchor("muster", $$"""{ "kind": "addArmy", "army": {{Army("reserve", "west", "coldwell")}} }""")));

        Assert.Equal([new ArmyAt("reserve", "coldwell")], scenario.Anchors[0].Preconditions);
    }

    private static string Valid =>
        TestScenario.WithAnchors(Json(armies: [Army("raiders", "east", "ashford")]), EffectScenario.Anchor("omen", "", Preconditions));
}
