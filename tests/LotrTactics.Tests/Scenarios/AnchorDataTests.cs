using LotrTactics.Core.Anchors;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.Scenarios;

/// <summary>Anchors are scenario data (ADR-0005): they load from the scenario file, and wrong ones are rejected.</summary>
public class AnchorDataTests
{
    private const string Meeting =
        """
        {
          "id": "meeting",
          "name": "The meeting",
          "probability": 0.5,
          "preconditions": [
            { "kind": "atPlace", "characters": ["walker", "loner"], "place": "dunmere" },
            { "kind": "dateWindow", "from": "24 September 3018", "to": "30 September 3018" },
            { "kind": "notFired", "anchor": "parting" }
          ],
          "effects": [
            { "kind": "joinCompany", "character": "loner", "companyOf": "walker" },
            { "kind": "moveCharacter", "character": "friend", "place": "coldwell" }
          ],
          "template": "{date}: the loner joins the walkers."
        }
        """;

    private const string Parting =
        """
        {
          "id": "parting",
          "name": "The parting",
          "probability": 1,
          "preconditions": [ { "kind": "fired", "anchor": "meeting" } ],
          "effects": [ { "kind": "leaveCompany", "character": "friend" } ],
          "template": "{date}: the friend goes."
        }
        """;

    private static string Json => TestScenario.WithAnchors(TestScenario.TravelJson(walkerGoes: "dunmere", withLoner: true), Meeting, Parting);

    [Fact]
    public void AnchorsLoadWithTheirPreconditionsAndEffectsInOrder()
    {
        var scenario = TestScenario.Load(Json, TestScenario.TravelMap);

        Assert.Equal(["meeting", "parting"], scenario.Anchors.Select(a => a.Id));
        var meeting = scenario.Anchors[0];
        Assert.Equal(("The meeting", 0.5), (meeting.Name, meeting.Probability));
        Assert.Equal(["walker", "loner"], Assert.IsType<CharactersAtPlace>(meeting.Preconditions[0]).Characters);
        Assert.Equal(
            new DateWindow(scenario.Calendar.Parse("24 September 3018"), scenario.Calendar.Parse("30 September 3018")),
            meeting.Preconditions[1]);
        Assert.Equal(new AnchorNotFired("parting"), meeting.Preconditions[2]);
        Assert.Equal([new JoinCompany("loner", "walker"), new MoveCharacter("friend", "coldwell")], meeting.Effects);
        Assert.Equal("{date}: the loner joins the walkers.", meeting.Template.Text);
        Assert.Equal([new AnchorFired("meeting")], scenario.Anchors[1].Preconditions);
        Assert.Equal([new LeaveCompany("friend")], scenario.Anchors[1].Effects);
    }

    [Fact]
    public void AnAnchorCanBeAHingeGiveItsSourceAndNameTheAnchorItFollows()
    {
        string json = TestScenario.Replace(Json, "\"name\": \"The meeting\",", "\"name\": \"The meeting\", \"hinge\": true, \"source\": \"a legend of Dunmere\",");

        var scenario = TestScenario.Load(
            TestScenario.Replace(json, "\"name\": \"The parting\",", "\"name\": \"The parting\", \"follows\": \"meeting\","), TestScenario.TravelMap);

        Assert.Equal(
            [(true, "a legend of Dunmere", null), (false, null, "meeting")],
            scenario.Anchors.Select(a => (a.Hinge, a.Source, a.Follows)));
    }

    [Fact]
    public void AScenarioNeedsNoAnchors()
    {
        Assert.Empty(TestScenario.Load(TestScenario.TravelJson(walkerGoes: "dunmere"), TestScenario.TravelMap).Anchors);
    }

    [Theory]
    [InlineData("\"id\": \"parting\"", "\"id\": \"meeting\"", "anchors[1].id", "unique")]
    [InlineData("\"id\": \"parting\"", "\"id\": \" \"", "anchors[1].id", "unique")]
    [InlineData("\"name\": \"The parting\",", "", "AnchorData", "'name'")]
    [InlineData("\"probability\": 0.5", "\"probability\": 1.5", "anchors[0].probability", "from 0 to 1")]
    [InlineData("\"probability\": 0.5", "\"probability\": -0.1", "anchors[0].probability", "from 0 to 1")]
    [InlineData("\"characters\": [\"walker\", \"loner\"]", "\"characters\": [\"walker\", \"stranger\"]", "anchors[0].preconditions[0].characters[1]", "stranger")]
    [InlineData("\"characters\": [\"walker\", \"loner\"]", "\"characters\": []", "anchors[0].preconditions[0].characters", "at least one")]
    [InlineData("\"loner\"], \"place\": \"dunmere\"", "\"loner\"], \"place\": \"eastmoor\"", "anchors[0].preconditions[0].place", "eastmoor")]
    [InlineData("\"from\": \"24 September 3018\"", "\"from\": \"31 September 3018\"", "anchors[0].preconditions[1].from", "September has 30 days")]
    [InlineData("\"from\": \"24 September 3018\", \"to\": \"30 September 3018\"", "\"from\": \"30 September 3018\", \"to\": \"24 September 3018\"", "anchors[0].preconditions[1]", "after")]
    [InlineData(", \"from\": \"24 September 3018\", \"to\": \"30 September 3018\"", "", "anchors[0].preconditions[1]", "\"from\"")]
    [InlineData("\"kind\": \"notFired\", \"anchor\": \"parting\"", "\"kind\": \"notFired\", \"anchor\": \"farewell\"", "anchors[0].preconditions[2].anchor", "farewell")]
    [InlineData("\"kind\": \"fired\", \"anchor\": \"meeting\"", "\"kind\": \"fired\", \"anchor\": \"parting\"", "anchors[1].preconditions[0].anchor", "itself")]
    [InlineData("\"kind\": \"atPlace\"", "\"kind\": \"nearPlace\"", "nearPlace", "")]
    [InlineData("\"companyOf\": \"walker\"", "\"companyOf\": \"stranger\"", "anchors[0].effects[0].companyOf", "stranger")]
    [InlineData("\"companyOf\": \"walker\"", "\"companyOf\": \"loner\"", "anchors[0].effects[0].companyOf", "who joins")]
    [InlineData("\"character\": \"friend\", \"place\": \"coldwell\"", "\"character\": \"friend\", \"place\": \"eastmoor\"", "anchors[0].effects[1].place", "eastmoor")]
    [InlineData("\"kind\": \"leaveCompany\", \"character\": \"friend\"", "\"kind\": \"leaveCompany\", \"character\": \"stranger\"", "anchors[1].effects[0].character", "stranger")]
    [InlineData("\"kind\": \"leaveCompany\"", "\"kind\": \"vanish\"", "vanish", "")]
    [InlineData("\"name\": \"The parting\",", "\"name\": \"The parting\", \"follows\": \"farewell\",", "anchors[1].follows", "farewell")]
    [InlineData("\"{date}: the friend goes.\"", "\"{date}: the friend leaves {place}.\"", "anchors[1].template", "{place}")]
    public void InvalidAnchorsAreRejectedWithTheirLocation(string valid, string invalid, string expectedLocation, string expectedReason)
    {
        Assert.Single(Occurrences(Json, valid));

        var e = Assert.Throws<ScenarioException>(
            () => TestScenario.Load(Json.Replace(valid, invalid, StringComparison.Ordinal), TestScenario.TravelMap));

        Assert.Contains("scenario.json", e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedLocation, e.Message, StringComparison.Ordinal);
        Assert.Contains(expectedReason, e.Message, StringComparison.Ordinal);
    }

    /// <summary>The viewer shows an anchor under the one it follows, which a circle has no place for.</summary>
    [Theory]
    [InlineData(0, "a", "'a' follows 'a'")]
    [InlineData(1, "c", "'b' follows 'c', which follows 'b'")]
    [InlineData(1, "d", "'b' follows 'd', which follows 'c', which follows 'b'")]
    public void AnchorsThatFollowOneAnotherInACircleAreRejected(int index, string follows, string circle)
    {
        string?[] followed = [null, "a", "b", "c"];
        followed[index] = follows;

        var e = Assert.Throws<ScenarioException>(() => TestScenario.Load(
            TestScenario.TravelJson(walkerGoes: "dunmere"), TestScenario.TravelMap, [.. "abcd".Select((id, i) => Following($"{id}", followed[i]))]));

        Assert.Contains($"anchors[{index}].follows goes round in a circle: {circle}.", e.Message, StringComparison.Ordinal);
    }

    private static string Following(string id, string? follows) =>
        TestScenario.Replace(
            EffectScenario.Anchor(id, ""), $"\"id\": \"{id}\",", $"\"id\": \"{id}\", \"follows\": {(follows is null ? "null" : $"\"{follows}\"")},");

    private static IEnumerable<int> Occurrences(string text, string value)
    {
        for (int at = text.IndexOf(value, StringComparison.Ordinal); at >= 0; at = text.IndexOf(value, at + 1, StringComparison.Ordinal))
        {
            yield return at;
        }
    }
}
