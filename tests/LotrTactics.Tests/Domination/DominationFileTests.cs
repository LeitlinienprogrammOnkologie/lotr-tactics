using LotrTactics.Core.Characters;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Domination.DominationScenario;

namespace LotrTactics.Tests.Domination;

/// <summary>
/// A scenario can start a character dominated, naming their dominator (spec "Domination"): a character at the same
/// place, on another side. The run starts them subdued, held by their dominator. Data that is wrong fails to load,
/// naming the field. The scenarios are <see cref="DominationScenario"/>s.
/// </summary>
public class DominationFileTests
{
    [Fact]
    public void ACharacterCanStartDominatedAndTheRunExposesThemAsSubduedAndNamesTheirDominator()
    {
        var scenario = Load(Json());

        Assert.Equal("counsellor", scenario.Character("king").DominatedBy);
        Assert.Null(scenario.Character("guard").DominatedBy);
        var run = Run.Start(scenario, seed: 1);
        Assert.Equal((CharacterState.Subdued, "counsellor"), (run.StateOf("king"), run.DominatorOf("king")));
        Assert.Equal((CharacterState.Active, null), (run.StateOf("guard"), run.DominatorOf("guard")));
        Assert.Empty(run.StateChanges);
        Assert.Throws<KeyNotFoundException>(() => run.DominatorOf("nobody"));
    }

    [Fact]
    public void ANeutralCharacterCanBeDominatedAndANeutralCanDominate()
    {
        // The warden of the neutral woods, held by the counsellor; then the king, held by the warden.
        string json = TestScenario.Replace(Json(""), "\"members\": [\"counsellor\"], \"at\": \"ashford\"", "\"members\": [\"counsellor\"], \"at\": \"dunmere\"");
        var held = Load(TestScenario.Replace(json, "{ \"id\": \"warden\", \"name\": \"The warden\"", "{ \"id\": \"warden\", \"name\": \"The warden\", \"dominatedBy\": \"counsellor\""));
        var holding = Load(TestScenario.Replace(Json(""), "\"members\": [\"warden\"], \"at\": \"dunmere\"", "\"members\": [\"warden\"], \"at\": \"ashford\"").Replace(
            "{ \"id\": \"king\", \"name\": \"The king\"", "{ \"id\": \"king\", \"name\": \"The king\", \"dominatedBy\": \"warden\"", StringComparison.Ordinal));

        Assert.Equal("counsellor", Run.Start(held, seed: 1).DominatorOf("warden"));
        Assert.Equal("warden", Run.Start(holding, seed: 1).DominatorOf("king"));
    }

    [Fact]
    public void ANeutralCanDominateANeutralSinceNeutralIsNoSide()
    {
        // The horde made neutral, and its counsellor moved to Dunmere to hold the warden of the neutral woods.
        string json = TestScenario.Replace(Json(""), "\"members\": [\"counsellor\"], \"disposition\": -80", "\"members\": [\"counsellor\"], \"disposition\": 0");
        json = TestScenario.Replace(json, "\"members\": [\"counsellor\"], \"at\": \"ashford\"", "\"members\": [\"counsellor\"], \"at\": \"dunmere\"");
        json = TestScenario.Replace(json, "{ \"id\": \"warden\", \"name\": \"The warden\"", "{ \"id\": \"warden\", \"name\": \"The warden\", \"dominatedBy\": \"counsellor\"");

        var run = Run.Start(Load(json), seed: 1);

        Assert.Equal((CharacterState.Subdued, "counsellor"), (run.StateOf("warden"), run.DominatorOf("warden")));
    }

    [Fact]
    public void AScenarioWithNoOneDominatedNeedsNoTemplateForADominationEnding()
    {
        var scenario = Load(TestScenario.Replace(Json(""), DominationEndsTemplate + ",", ""));

        Assert.Null(scenario.Templates.DominationEnds);
        Assert.All(scenario.Characters, c => Assert.Null(c.DominatedBy));
    }

    [Theory]
    [InlineData(KingsDomination, "\"dominatedBy\": \"stranger\"", "characters[0].dominatedBy", "'stranger', who is not one of the scenario's characters")]
    [InlineData(KingsDomination, "\"dominatedBy\": \"king\"", "characters[0].dominatedBy", "'king', who cannot dominate themselves")]
    [InlineData(KingsDomination, "\"dominatedBy\": \"guard\"", "characters[0].dominatedBy", "'guard', who is on the good side, as 'king' is")]
    [InlineData(KingsDomination, "\"dominatedBy\": \"warden\"", "characters[0].dominatedBy", "'warden', who starts at 'dunmere', not at 'ashford' where 'king' does")]
    [InlineData("\"name\": \"The counsellor\"", "\"name\": \"The counsellor\", \"dominatedBy\": \"guard\"", "characters[0].dominatedBy", "'counsellor', who starts dominated themselves")]
    [InlineData(DominationEndsTemplate + ",", "", "templates.dominationEnds", "is needed, because of characters[0].dominatedBy")]
    [InlineData("hold of {dominator}", "hold of {company}", "templates.dominationEnds", "{company}")]
    [InlineData(KingsDomination, "\"dominatedBy\": 3", "characters[0].dominatedBy", "")]
    public void InvalidDominationsAndDominationTemplatesAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        string json = Json();
        Assert.Contains(valid, json, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(json.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }
}
