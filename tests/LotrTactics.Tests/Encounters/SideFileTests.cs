using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Encounters;

/// <summary>
/// Sides come from dispositions (design §5): a faction's, which its members share, or a factionless character's own.
/// From -100 to 100, a disposition of 60 or more puts them on the good side and -60 or less on the evil side; anything in
/// between is neutral. These are the sides they start on: a run can move a faction's disposition
/// (<see cref="Sway.DispositionTests"/>).
/// </summary>
public class SideFileTests
{
    private const string RiderInHunters = "\"members\": [\"rider\"] }";
    private const string RiderCharacter = "{ \"id\": \"rider\", \"name\": \"The rider\"";

    [Theory]
    [InlineData(100, "good")]
    [InlineData(60, "good")]
    [InlineData(59, "neutral")]
    [InlineData(0, "neutral")]
    [InlineData(-59, "neutral")]
    [InlineData(-60, "evil")]
    [InlineData(-100, "evil")]
    public void AFactionsMembersAreOnTheSideItsDispositionPutsIt(int disposition, string id)
    {
        var side = TestSides.Of(id);
        var scenario = EncounterScenario.Load(EncounterScenario.Json(friend: new Stats(), travellersDisposition: disposition));

        Assert.Equal(disposition, scenario.Factions[0].Dispositions.Toward(TestSides.Good));
        Assert.Equal(side, scenario.SideOf("walker"));
        Assert.Equal(side, scenario.SideOf("friend"));
        Assert.Equal(TestSides.Evil, scenario.SideOf("rider"));
    }

    [Fact]
    public void AFactionWithoutADispositionIsNeutral()
    {
        string json = EncounterScenario.Json().Replace("\"disposition\": -100, ", "", StringComparison.Ordinal);

        var scenario = EncounterScenario.Load(json);

        Assert.Equal(Dispositions.None, scenario.Factions[1].Dispositions);
        Assert.Equal(Side.Neutral, scenario.SideOf("rider"));
    }

    [Theory]
    [InlineData(", \"disposition\": -70", "evil")]
    [InlineData(", \"disposition\": 75", "good")]
    [InlineData("", "neutral")]
    public void AFactionlessCharacterIsOnTheSideOfTheirOwnDisposition(string disposition, string id)
    {
        var side = TestSides.Of(id);
        string json = EncounterScenario.Json()
            .Replace(RiderInHunters, "\"members\": [] }", StringComparison.Ordinal)
            .Replace(RiderCharacter, RiderCharacter + disposition, StringComparison.Ordinal);

        var scenario = EncounterScenario.Load(json);

        Assert.Null(scenario.FactionOf("rider"));
        Assert.Equal(side, scenario.SideOf("rider"));
    }

    [Theory]
    [InlineData("\"disposition\": -100", "\"disposition\": -101", "factions[1].disposition", "from -100 to 100")]
    [InlineData("\"disposition\": 100", "\"disposition\": 101", "factions[0].disposition", "from -100 to 100")]
    [InlineData(RiderCharacter, RiderCharacter + ", \"disposition\": -100", "characters[1].disposition", "faction 'hunters'")]
    [InlineData("\"subdued\": \"{date}: {character} is taken by {company}.\",", "", "templates.subdued", "sides")]
    [InlineData("\"encounterAtPlace\": \"{date}: {searcher} fall upon {company} at {place}.\",", "", "templates.encounterAtPlace", "sides")]
    [InlineData("fall upon {company} between {from} and {to}", "fall upon {company} at {place}", "templates.encounterOnRoute", "{place}")]
    [InlineData("gets away from {company}", "gets away from {place}", "templates.escape", "{place}")]
    public void InvalidDispositionsAndEncounterTemplatesAreRejectedWithTheirLocation(
        string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = EncounterScenario.Json().ReplaceLineEndings("\n");
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => EncounterScenario.Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWithEveryoneNeutralNeedsNoEncounterTemplates()
    {
        string json = EncounterScenario.Json(travellersDisposition: 0, huntersDisposition: 0);
        foreach (string key in new[] { "encounterAtPlace", "encounterOnRoute", "subdued", "killed", "escape" })
        {
            json = string.Join('\n', json.ReplaceLineEndings("\n").Split('\n').Where(line => !line.Contains($"\"{key}\"", StringComparison.Ordinal)));
        }

        var scenario = EncounterScenario.Load(json);

        Assert.Null(scenario.Templates.Subdued);
    }
}
