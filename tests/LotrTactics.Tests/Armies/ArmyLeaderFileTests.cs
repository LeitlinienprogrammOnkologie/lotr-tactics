using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// A scenario can name a character as an army's leader (spec "World model additions"). The leader exists, is on the
/// army's side, leads no other army and starts in a company at the army's place, apart from other armies' leaders. The
/// <c>battles</c> section gives the leadership bonus and the leaderless morale loss. Bad data fails to load, naming the
/// field.
/// </summary>
public class ArmyLeaderFileTests
{
    private static readonly Person[] People =
    [
        new("king", "west", "ashford", Company: "court"),
        new("marshal", "west", "brookend"),
        new("warlord", "east", "ashford"),
    ];

    [Fact]
    public void AScenarioCanNameACharacterAsAnArmysLeader()
    {
        var scenario = Load(JsonWithPeople([Led(Army("riders", "west", "ashford"), "king"), Army("raiders", "east", "coldwell")], People));

        Assert.Equal(["king", null], scenario.Armies.Select(a => a.Leader));
    }

    [Theory]
    [InlineData("\"leader\": \"king\"", "\"leader\": \"nobody\"", "armies[0].leader", "names 'nobody', who is not one of the scenario's characters")]
    [InlineData("\"leader\": \"king\"", "\"leader\": \"warlord\"", "armies[0].leader", "names 'warlord', who is on the evil side, but the army's faction 'west' is on the good side")]
    [InlineData("\"leader\": \"marshal\"", "\"leader\": \"king\"", "armies[1].leader", "names 'king', who already leads the army 'riders'")]
    [InlineData("\"court\", \"name\": \"The court\", \"members\": [\"king\"], \"at\": \"ashford\"", "\"court\", \"name\": \"The court\", \"members\": [\"king\"], \"at\": \"dunmere\"", "armies[0].leader", "names 'king', whose company 'court' starts at 'dunmere', not at the army's place 'ashford'")]
    [InlineData("\"armyLeaderless\": \"{date}: {army} lose {character} and fight on without a leader.\",", "", "templates.armyLeaderless", "is needed, because armies[0] has a leader")]
    [InlineData("{army} lose {character}", "{army} lose {leader}", "templates.armyLeaderless", "{leader}")]
    public void BadLeaderDataFailsToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = JsonWithPeople([Led(Army("riders", "west", "ashford"), "king"), Led(Army("guard", "west", "brookend"), "marshal")], People);

        AssertFails(json, valid, invalid, expectedLocation, expectedReason);
    }

    [Fact]
    public void TwoArmiesLeadersMayNotStartInTheSameCompany()
    {
        string json = JsonWithPeople(
            [Led(Army("riders", "west", "ashford"), "king"), Led(Army("guard", "west", "ashford"), "marshal")],
            [new("king", "west", "ashford", Company: "court"), new("marshal", "west", "ashford", Company: "court")]);

        AssertFails(json, "", "", "armies[1].leader", "names 'marshal', who travels in the company 'court' with 'king', the leader of the army 'riders'");
    }

    [Theory]
    [InlineData("\"leader\": \"marshal\"", "\"leader\": \"king\"", "anchors[0].effects[0].army.leader", "names 'king', who already leads the army 'riders'")]
    [InlineData("\"leader\": \"marshal\"", "\"leader\": \"warlord\"", "anchors[0].effects[0].army.leader", "names 'warlord', who is on the evil side, but the army's faction 'west' is on the good side")]
    public void AnArmyAnAnchorAddsIsLedByTheSameRules(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = TestScenario.WithAnchors(
            WithArmyAppears(JsonWithPeople([Led(Army("riders", "west", "ashford"), "king")], People)),
            EffectScenario.Anchor("muster", $$"""{ "kind": "addArmy", "army": {{Led(Army("guard", "west", "brookend"), "marshal")}} }"""));

        AssertFails(json, valid, invalid, expectedLocation, expectedReason);
    }

    [Fact]
    public void AnAnchorAddingALedArmyNeedsTheLeaderlessTemplate()
    {
        string json = TestScenario.WithAnchors(
            WithArmyAppears(JsonWithPeople([], People)),
            EffectScenario.Anchor("muster", $$"""{ "kind": "addArmy", "army": {{Led(Army("guard", "west", "brookend"), "marshal")}} }"""));

        AssertFails(
            json,
            "\"armyLeaderless\": \"{date}: {army} lose {character} and fight on without a leader.\",",
            "",
            "templates.armyLeaderless",
            "is needed, because anchors[0].effects[0].army has a leader");
    }

    [Theory]
    [InlineData("\"leadershipBonus\": 0.05", "\"leadershipBonus\": -0.1", "battles.leadershipBonus", "must be 0 or more, but is -0.1")]
    [InlineData("\"leaderlessMoraleLoss\": 20", "\"leaderlessMoraleLoss\": -5", "battles.leaderlessMoraleLoss", "must be 0 or more, but is -5")]
    public void BadLeadershipValuesFailToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = JsonWithPeople(
            [Led(Army("riders", "west", "ashford"), "king")], People, battles: "{ \"leadershipBonus\": 0.05, \"leaderlessMoraleLoss\": 20 }");
        Assert.Equal(0.05, Load(json).Battles.LeadershipBonus);
        Assert.Equal(20, Load(json).Battles.LeaderlessMoraleLoss);

        AssertFails(json, valid, invalid, expectedLocation, expectedReason);
    }

    [Fact]
    public void AScenarioWithoutLeadersNeedsNoLeaderlessTemplate()
    {
        string json = JsonWithPeople([Army("riders", "west", "ashford")], People)
            .Replace("\"armyLeaderless\": \"{date}: {army} lose {character} and fight on without a leader.\",", "", StringComparison.Ordinal);

        Assert.Null(Load(json).Templates.ArmyLeaderless);
    }

    private static void AssertFails(string json, string valid, string invalid, string expectedLocation, string expectedReason)
    {
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(valid.Length == 0 ? json : json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }
}
