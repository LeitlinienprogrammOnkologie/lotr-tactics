using LotrTactics.Core.Decisions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.GoalArmy;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// Scenarios give armies and characters weighted goals to hold, capture and protect places (design §7, spec "Goals").
/// A goal naming a place not on the map, or capturing a place the striver's own side owns, fails to load, naming the field.
/// </summary>
public class ArmyGoalFileTests
{
    [Fact]
    public void ArmiesAndCharactersCanHoldCaptureAndProtectPlacesWithWeights()
    {
        var scenario = Load(Valid());

        Assert.Equal(
            [new HoldPlaceGoal("ashford", 2), new CapturePlaceGoal("coldwell", 1.5), new ProtectPlaceGoal("brookend", 0.5)],
            scenario.Armies.Single().Goals);
        Assert.Equal(
            [new ProtectPlaceGoal("ashford", 1), new CapturePlaceGoal("coldwell", 3), new HoldPlaceGoal("brookend", 1)],
            scenario.Character("scout").Goals);
    }

    [Theory]
    [InlineData("\"holdPlace\", \"place\": \"ashford\"", "\"holdPlace\", \"place\": \"nowhere\"", "armies[0].goals[0].place", "'nowhere', which is not a place on the map")]
    [InlineData("\"capturePlace\", \"place\": \"coldwell\", \"weight\": 1.5", "\"capturePlace\", \"place\": \"nowhere\", \"weight\": 1.5", "armies[0].goals[1].place", "'nowhere', which is not a place on the map")]
    [InlineData("\"protectPlace\", \"place\": \"brookend\", \"weight\": 0.5", "\"protectPlace\", \"place\": \"nowhere\", \"weight\": 0.5", "armies[0].goals[2].place", "'nowhere', which is not a place on the map")]
    [InlineData("\"protectPlace\", \"place\": \"ashford\"", "\"protectPlace\", \"place\": \"nowhere\"", "characters[0].goals[0].place", "'nowhere', which is not a place on the map")]
    [InlineData("\"holdPlace\", \"place\": \"ashford\", \"weight\": 2", "\"holdPlace\", \"place\": \"ashford\", \"weight\": 0", "armies[0].goals[0].weight", "must be more than 0, but is 0")]
    [InlineData("\"capturePlace\", \"place\": \"coldwell\", \"weight\": 1.5", "\"capturePlace\", \"place\": \"ashford\", \"weight\": 1.5", "armies[0].goals[1].place", "'ashford', which the army's own side owns already")]
    [InlineData("\"capturePlace\", \"place\": \"coldwell\", \"weight\": 3", "\"capturePlace\", \"place\": \"dunmere\", \"weight\": 3", "characters[0].goals[1].place", "'dunmere', which the character's own side owns already")]
    public void BadPlaceGoalsFailToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Valid();
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnArmyCanCaptureAPlaceThatANeutralOrHostileFactionOwns()
    {
        string json = Valid().Replace(
            Goal("capturePlace", "coldwell", 1.5), Goal("capturePlace", "brookend", 1.5), StringComparison.Ordinal);

        var scenario = Load(json);

        Assert.Contains(new CapturePlaceGoal("brookend", 1.5), scenario.Armies.Single().Goals);
    }

    [Fact]
    public void TheArmyCautionMustNotBeNegative()
    {
        var e = Assert.Throws<ScenarioException>(() => Load(Json(battles: """{ "armyCaution": -0.5 }""")));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains("battles.armyCaution must be 0 or more, but is -0.5.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithoutTheArmyCautionHasOneOf0Point1()
    {
        Assert.Equal(0.1, Load(Json()).Battles.ArmyCaution);
        Assert.Equal(0.1, Load(Json(battles: "{ }")).Battles.ArmyCaution);
        Assert.Equal(0.4, Load(Json(battles: """{ "armyCaution": 0.4 }""")).Battles.ArmyCaution);
    }

    [Fact]
    public void AnArmyAnAnchorAddsCannotCaptureAPlaceItsOwnSideOwns()
    {
        string json = ValidWithAnchor($$"""{ "kind": "addArmy", "army": {{Army("reserve", "east", "coldwell", 300, Goal("capturePlace", "coldwell"))}} }""");

        var e = Assert.Throws<ScenarioException>(() => Load(json));

        Assert.Contains(
            "anchors[0].effects[0].army.goals[0].place names 'coldwell', which the army's own side owns already", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEdgePlaceCanBeHeldAndProtected()
    {
        var scenario = LoadWithEdge(Valid());

        Assert.True(scenario.Map.Place("brookend").Edge);
        Assert.Contains(new ProtectPlaceGoal("brookend", 0.5), scenario.Armies.Single().Goals);
        Assert.Contains(new HoldPlaceGoal("brookend", 1), scenario.Character("scout").Goals);
    }

    [Theory]
    [InlineData("\"protectPlace\", \"place\": \"brookend\"", "armies[0].goals[2].place")]
    [InlineData("\"holdPlace\", \"place\": \"brookend\"", "characters[0].goals[2].place")]
    public void NoArmyOrCharacterCanStriveToCaptureAnEdgePlace(string goal, string expectedLocation) =>
        AssertEdgeCaptureRejected(TestScenario.Replace(Valid(), goal, "\"capturePlace\", \"place\": \"brookend\""), expectedLocation);

    [Fact]
    public void NoAnchorCanGiveAnArmyOrCharacterAGoalToCaptureAnEdgePlace()
    {
        string capture = Goal("capturePlace", "brookend");

        AssertEdgeCaptureRejected(
            ValidWithAnchor($$"""{ "kind": "addArmy", "army": {{Army("reserve", "east", "coldwell", 300, capture)}} }"""), "anchors[0].effects[0].army.goals[0].place");
        AssertEdgeCaptureRejected(
            ValidWithAnchor($$"""{ "kind": "rewriteArmyGoals", "army": "guard", "goals": [ {{capture}} ] }"""), "anchors[0].effects[0].goals[0].place");
        AssertEdgeCaptureRejected(
            ValidWithAnchor($$"""{ "kind": "rewriteGoals", "character": "scout", "goals": [ {{capture}} ] }"""), "anchors[0].effects[0].goals[0].place");
    }

    /// <summary>Checks that <paramref name="json"/> loads while Brookend is an ordinary place, and not once it is an edge place.</summary>
    private static void AssertEdgeCaptureRejected(string json, string expectedLocation)
    {
        _ = Load(json);

        var e = Assert.Throws<ScenarioException>(() => LoadWithEdge(json));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains($"{expectedLocation} names 'brookend', an edge place, which no army can capture.", e.Message, StringComparison.Ordinal);
    }

    /// <summary><see cref="Valid"/> with an anchor that applies <paramref name="effect"/>, and the templates it needs.</summary>
    private static string ValidWithAnchor(string effect) =>
        TestScenario.WithAnchors(
            Valid().Replace(
                "\"start\": \"{date}: the run starts.\",",
                "\"start\": \"{date}: the run starts.\", \"armyAppears\": \"{date}: {army} appear at {place}.\", \"effectSkipped\": \"{date}: {anchor} passes {subject} by.\",",
                StringComparison.Ordinal),
            EffectScenario.Anchor("muster", effect));

    /// <summary>
    /// The west's guard and the west's scout, each with a goal of each kind. The west owns Ashford and Dunmere, the east
    /// owns Coldwell, and the hillfolk own Brookend.
    /// </summary>
    private static string Valid() =>
        Json(
            armies: [Army("guard", "west", "ashford", 500, Goal("holdPlace", "ashford", 2), Goal("capturePlace", "coldwell", 1.5), Goal("protectPlace", "brookend", 0.5))],
            places: [Place("ashford", owner: "west"), Place("brookend", owner: "hillfolk"), Place("coldwell", owner: "east"), Place("dunmere", owner: "west")],
            scouts: new Scouts("west", "ashford"))
        .Replace(
            "\"goals\": [],",
            $"\"goals\": [{Goal("protectPlace", "ashford")}, {Goal("capturePlace", "coldwell", 3)}, {Goal("holdPlace", "brookend")}],",
            StringComparison.Ordinal);
}
