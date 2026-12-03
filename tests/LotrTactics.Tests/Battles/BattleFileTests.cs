using LotrTactics.Core.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// A scenario's <c>battles</c> section gives the casualty rate, the noise on casualties, the morale lost for losing
/// strength, and the morale below which an army breaks and routs (design §9, §16), and a scenario with armies needs the
/// battle templates. Bad data fails to load, naming the
/// field.
/// </summary>
public class BattleFileTests
{
    [Theory]
    [InlineData("\"casualtyRate\": 0.1", "\"casualtyRate\": 0", "battles.casualtyRate", "must be more than 0, but is 0")]
    [InlineData("\"casualtyRate\": 0.1", "\"casualtyRate\": -0.5", "battles.casualtyRate", "must be more than 0, but is -0.5")]
    [InlineData("\"noise\": 0.2", "\"noise\": -0.1", "battles.noise", "must be 0 or more, but is -0.1")]
    [InlineData("\"moraleLoss\": 100", "\"moraleLoss\": -1", "battles.moraleLoss", "must be 0 or more, but is -1")]
    [InlineData("\"breakThreshold\": 0", "\"breakThreshold\": 101", "battles.breakThreshold", "must be from 0 to 100, but is 101")]
    [InlineData("\"routThreshold\": 0", "\"routThreshold\": -1", "battles.routThreshold", "must be from 0 to 100, but is -1")]
    [InlineData("\"routThreshold\": 0", "\"routThreshold\": 5", "battles.routThreshold", "must not be more than battles.breakThreshold (0), but is 5")]
    [InlineData("\"armyRetreats\": \"{date}: {army} fall back from {from} to {to}.\",", "", "templates.armyRetreats", "is needed, because the scenario has armies")]
    [InlineData("\"armyRouts\": \"{date}: {army} break and scatter at {place}.\",", "", "templates.armyRouts", "is needed, because the scenario has armies")]
    [InlineData("\"battleBegins\": \"{date}: battle is joined at {place}.\",", "", "templates.battleBegins", "is needed, because the scenario has armies")]
    [InlineData("\"armyDestroyed\": \"{date}: {army} are destroyed at {place}.\",", "", "templates.armyDestroyed", "is needed, because the scenario has armies")]
    [InlineData("ends after {days} days", "ends after {rounds} days", "templates.battleEnds", "{rounds}")]
    [InlineData("the good side lost {losses:good}", "the good side lost {losses:west}", "templates.battleEnds", "{losses:west}")]
    [InlineData("the good side lost {losses:good}", "the good side lost {goodLosses}", "templates.battleEnds", "{goodLosses}")]
    public void BadBattleDataFailsToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Json(armies: [Army("guard", "west", "ashford"), Army("raiders", "east", "ashford")], battles: BattleSection());
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryBattleValueMayBeLeftOut()
    {
        string json = Json(armies: [Army("guard", "west", "ashford"), Army("raiders", "east", "ashford")], battles: "{ }");

        Assert.Equal(2, Load(json).Armies.Count);
    }
}
