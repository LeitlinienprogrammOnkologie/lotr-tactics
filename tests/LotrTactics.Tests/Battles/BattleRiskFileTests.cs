using LotrTactics.Core.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// The danger characters face in battle is read from the <c>battles</c> section (design §9, §16), and a scenario with
/// armies and characters on sides needs the templates for a character killed or taken in battle. Bad data fails to load,
/// naming the field.
/// </summary>
public class BattleRiskFileTests
{
    private const string Killed = "\"killedInBattle\": \"{date}: {character} falls fighting {army} at {place}.\",";
    private const string Taken = "\"takenInBattle\": \"{date}: {character} is taken by {army} at {place}.\",";

    [Fact]
    public void TheBattleDangerIsReadFromTheBattlesSectionAndIs2IfLeftOut()
    {
        Assert.Equal(3.5, Load(WithPeople("""{ "battleDanger": 3.5 }""")).Battles.BattleDanger);
        Assert.Equal(2, Load(WithPeople("{ }")).Battles.BattleDanger);
    }

    [Theory]
    [InlineData("\"battleDanger\": 1", "\"battleDanger\": -1", "battles.battleDanger", "must be 0 or more, but is -1")]
    [InlineData(Killed, "", "templates.killedInBattle", "is needed, because the scenario has armies and characters on sides")]
    [InlineData(Taken, "", "templates.takenInBattle", "is needed, because the scenario has armies and characters on sides")]
    [InlineData("is taken by {army}", "is taken by {company}", "templates.takenInBattle", "{company}")]
    public void BadBattleRiskDataFailsToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = WithPeople("""{ "battleDanger": 1 }""");
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithArmiesButNoCharactersOnSidesNeedsNoBattleRiskTemplates()
    {
        string json = Json(armies: [Army("guard", "west", "ashford")]).Replace(Killed, "", StringComparison.Ordinal).Replace(Taken, "", StringComparison.Ordinal);

        Assert.Single(Load(json).Armies);
    }

    private static string WithPeople(string battles) =>
        JsonWithPeople([Army("guard", "west", "ashford"), Army("raiders", "east", "ashford")], [new Person("squire", "west", "ashford")], battles);
}
