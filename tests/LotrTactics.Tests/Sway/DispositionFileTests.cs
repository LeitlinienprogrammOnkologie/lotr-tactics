using LotrTactics.Core.Anchors;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Sway.SwayScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// What moves a disposition is scenario data (ADR-0005): a faction marked fixed, an anchor's effect that shifts a
/// disposition, an anchor's precondition on a faction's side, and the templates for a change of side load from the
/// scenario file, and wrong ones are rejected, naming the field. The scenarios are <see cref="SwayScenario"/>s.
/// </summary>
public class DispositionFileTests
{
    [Fact]
    public void FixedFactionsShiftsAndSidePreconditionsLoad()
    {
        var scenario = Load(Valid);

        Assert.Equal([false, true, false], scenario.Factions.Select(f => f.Fixed));
        var anchor = Assert.Single(scenario.Anchors);
        Assert.Equal([new FactionOnSide(Woodfolk, Side.Neutral), new FactionOnSide(West, TestSides.Good)], anchor.Preconditions);
        Assert.Equal([new ShiftDisposition(Woodfolk, 25), new ShiftDisposition(East, -10)], anchor.Effects);
        Assert.Equal(
            [("joins:good", "{date}: {faction} join the good side."), ("joins:evil", "{date}: {faction} join the evil side."), ("fallsBackToNeutral", "{date}: {faction} fall back to neutral.")],
            new[] { scenario.Templates.Joins["good"], scenario.Templates.Joins["evil"], scenario.Templates.FallsBackToNeutral! }.Select(t => (t.Kind, t.Text)));
    }

    [Theory]
    [InlineData("\"faction\": \"woodfolk\", \"by\": 25", "\"faction\": \"south\", \"by\": 25", "anchors[0].effects[0].faction names 'south', which is not one of the scenario's factions.")]
    [InlineData("\"by\": 25", "\"by\": 0", "anchors[0].effects[0].by must be a whole number other than 0, but is 0.")]
    [InlineData("\"by\": 25", "\"by\": 2.5", "$.anchors[0].effects[0].by")]
    [InlineData("\"by\": 25", "\"by\": \"much\"", "$.anchors[0].effects[0].by")]
    [InlineData("\"faction\": \"woodfolk\", \"side\": \"neutral\"", "\"faction\": \"south\", \"side\": \"neutral\"", "anchors[0].preconditions[0].faction names 'south', which is not one of the scenario's factions.")]
    [InlineData("\"side\": \"neutral\"", "\"side\": \"wavering\"", "anchors[0].preconditions[0].side names 'wavering', which is not one of the scenario's sides ('good', 'evil') or \"neutral\".")]
    [InlineData("\"fixed\": true", "\"fixed\": \"yes\"", "$.factions[1].fixed")]
    [InlineData("{faction} join the good side.", "{faction} join {side}.", "sides[0].templates.joins: The template \"{date}: {faction} join {side}.\" uses the slot {side}")]
    public void BadDataFailsToLoadNamingTheField(string valid, string invalid, string reason)
    {
        Assert.Contains(valid, Valid, StringComparison.Ordinal);

        var e = Assert.Throws<ScenarioException>(() => Load(Valid.Replace(valid, invalid, StringComparison.Ordinal)));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("sides[0].templates.joins")]
    [InlineData("sides[1].templates.joins")]
    [InlineData("templates.fallsBackToNeutral")]
    public void AScenarioThatCanMoveADispositionNeedsTheTemplatesForAChangeOfSide(string key)
    {
        var e = Assert.Throws<ScenarioException>(() => Load(WithoutSideTemplate(Json(), key), Anchor("swaying", Shift(Woodfolk, +5))));

        Assert.Contains($"{key} is needed, because of anchors[0].effects[0].", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AScenarioWhereNothingCanMoveADispositionNeedsNoTemplatesForAChangeOfSide()
    {
        var scenario = Load(
            Json(fixedFactions: [Woodfolk], sideTemplates: false),
            Anchor("waiting", "", preconditions: OnSide(West, "good")),
            Anchor("unmoved", Shift(Woodfolk, +5)));

        Assert.Empty(scenario.Templates.Joins);
        Assert.Null(scenario.Templates.FallsBackToNeutral);
    }

    private static string Valid =>
        TestScenario.WithAnchors(
            Json(fixedFactions: [East]),
            Anchor("swaying", $"{Shift(Woodfolk, 25)}, {Shift(East, -10)}", preconditions: $"{OnSide(Woodfolk, "neutral")}, {OnSide(West, "good")}"));
}
