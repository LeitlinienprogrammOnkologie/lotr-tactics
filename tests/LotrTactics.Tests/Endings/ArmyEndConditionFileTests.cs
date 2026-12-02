using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Endings;

/// <summary>
/// A scenario can end on the war (spec "End conditions"): an "ownedBy" end condition names a place and a faction or a
/// side, and an "armiesBroken" one a faction. A scenario with armies needs the template for a place changing owner. Bad
/// data fails to load, naming the field.
/// </summary>
public class ArmyEndConditionFileTests
{
    private const string Ends =
        """
        { "kind": "ownedBy", "id": "falls", "place": "brookend", "faction": "east", "template": "{date}: {place} falls to {faction}." },
        { "kind": "ownedBy", "id": "held", "place": "coldwell", "side": "good", "template": "{date}: {place} is held by {faction}." },
        { "kind": "armiesBroken", "id": "broken", "faction": "east", "template": "{date}: {faction} have no army left." },
        """;

    [Fact]
    public void AScenarioCanEndOnAPlacesOwnerOrOnAFactionsArmiesBroken()
    {
        var scenario = Load(Valid());

        Assert.Equal(
            [
                new OwnedByEndCondition("falls", new OwnerTest("brookend", "east", null), scenario.EndConditions[0].Template),
                new OwnedByEndCondition("held", new OwnerTest("coldwell", null, TestSides.Good), scenario.EndConditions[1].Template),
            ],
            scenario.EndConditions.OfType<OwnedByEndCondition>());
        Assert.Equal("east", Assert.Single(scenario.EndConditions.OfType<ArmiesBrokenEndCondition>()).Faction);
    }

    [Theory]
    [InlineData("\"id\": \"falls\", \"place\": \"brookend\"", "\"id\": \"falls\", \"place\": \"rivendell\"", "endConditions[0].place", "names 'rivendell', which is not a place on the map")]
    [InlineData("\"faction\": \"east\", \"template\": \"{date}: {place} falls", "\"faction\": \"north\", \"template\": \"{date}: {place} falls", "endConditions[0].faction", "names 'north', which is not one of the scenario's factions")]
    [InlineData("\"faction\": \"east\", \"template\": \"{date}: {place} falls", "\"template\": \"{date}: {place} falls", "endConditions[0]", "must name a faction or a side")]
    [InlineData("\"faction\": \"east\", \"template\": \"{date}: {place} falls", "\"faction\": \"east\", \"side\": \"evil\", \"template\": \"{date}: {place} falls", "endConditions[0]", "names both a faction and a side")]
    [InlineData("\"side\": \"good\"", "\"side\": \"west\"", "endConditions[1].side", "names 'west', which is not one of the scenario's sides ('good', 'evil') or \"neutral\".")]
    [InlineData("\"side\": \"good\"", "\"side\": \"evil\"", "endConditions[1].place", "names 'coldwell', which 'east' owns when a run starts")]
    [InlineData("{place} falls to {faction}", "{place} falls to {army}", "endConditions[0].template", "{army}")]
    [InlineData("\"faction\": \"east\", \"template\": \"{date}: {faction} have", "\"faction\": \"north\", \"template\": \"{date}: {faction} have", "endConditions[2].faction", "names 'north', which is not one of the scenario's factions")]
    [InlineData("\"faction\": \"east\", \"template\": \"{date}: {faction} have", "\"faction\": \"hillfolk\", \"template\": \"{date}: {faction} have", "endConditions[2].faction", "names 'hillfolk', which fields no army")]
    [InlineData("{faction} have no army left", "{place} have no army left", "endConditions[2].template", "{place}")]
    [InlineData("\"placeCaptured\": \"{date}: {army} take {place} for {faction}.\",", "", "templates.placeCaptured", "is needed, because the scenario has armies")]
    [InlineData("{army} take {place} for {faction}", "{army} take {place} for {character}", "templates.placeCaptured", "{character}")]
    public void BadArmyEndConditionDataFailsToLoadNamingTheField(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Valid();
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    private static string Valid() =>
        Json(
            armies: [Army("guard", "west", "brookend"), Army("raiders", "east", "coldwell")],
            places: [Place("brookend", owner: "west"), Place("coldwell", owner: "east")],
            ends: Ends);
}
