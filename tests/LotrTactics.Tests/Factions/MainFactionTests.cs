using System.Text.Json.Nodes;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.GoldenRuns;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Factions;

/// <summary>
/// A character can name their main faction (spec "Main factions, regions and edge places", P5), instead of the faction
/// listing its members. A scenario does one or the other throughout, and everything else in it reads the same either way.
/// </summary>
public class MainFactionTests
{
    /// <summary>
    /// The succession scenario, but each character names their faction, and the king, who leads the realm, comes last among
    /// the characters.
    /// </summary>
    private static string Json { get; } = Replaced(
        SuccessionScenario.Json(),
        ("\"disposition\": 100, \"members\": [\"king\", \"heir\", \"nephew\"]", "\"disposition\": 100"),
        ("\"disposition\": -100, \"members\": [\"villain\"]", "\"disposition\": -100"),
        ("\"disposition\": 40, \"members\": [\"warden\"]", "\"disposition\": 40"),
        ("{ \"id\": \"king\", \"name\": \"The king\" },", ""),
        ("\"name\": \"The heir\"", "\"name\": \"The heir\", \"faction\": \"realm\""),
        ("\"name\": \"The nephew\"", "\"name\": \"The nephew\", \"faction\": \"realm\""),
        ("\"name\": \"The villain\"", "\"name\": \"The villain\", \"faction\": \"horde\""),
        (
            "\"name\": \"The warden\" }",
            "\"name\": \"The warden\", \"faction\": \"woods\" }, { \"id\": \"king\", \"name\": \"The king\", \"faction\": \"realm\" }"));

    /// <summary>
    /// The golden runs of the slices and the invented world, each of whose scenarios is one file with its factions and its
    /// characters. The War of the Ring's are in files of their own in its folder, so its run isn't among them.
    /// </summary>
    public static TheoryData<string> GoldenRuns => [.. GoldenRun.All.Where(r => r.IsFixture).Select(r => r.File)];

    [Fact]
    public void AFactionsMembersAreTheCharactersWhoNameItInTheScenariosOrderOfCharacters()
    {
        var scenario = SuccessionScenario.Load(Json);

        Assert.Equal(["heir", "nephew", "villain", "warden", "king"], scenario.Characters.Select(c => c.Id));
        Assert.Equal(["heir", "nephew", "king"], scenario.Faction(SuccessionScenario.Realm).Members);
        Assert.Equal(["villain"], scenario.Faction(SuccessionScenario.Horde).Members);
        Assert.Equal(["warden"], scenario.Faction(SuccessionScenario.Woods).Members);
        Assert.Equal(SuccessionScenario.Realm, scenario.FactionOf("king"));
        Assert.Equal("king", scenario.Faction(SuccessionScenario.Realm).Leader);
    }

    /// <summary>Where others name theirs, a character who names none may have a disposition of their own, and a faction no one names has no members.</summary>
    [Fact]
    public void ACharacterWhoNamesNoFactionIsFactionless()
    {
        var scenario = SuccessionScenario.Load(Replaced(
            Json, ("\"name\": \"The warden\", \"faction\": \"woods\"", "\"name\": \"The warden\", \"disposition\": -70"), (", \"leader\": \"warden\"", "")));

        Assert.Null(scenario.FactionOf("warden"));
        Assert.Equal("evil", Run.Start(scenario, seed: 1).SideOf("warden").Id);
        Assert.Empty(scenario.Faction(SuccessionScenario.Woods).Members);
    }

    [Fact]
    public void ACharacterCanNameAFactionInAnotherListedFileAndTheMembersComeInTheListedOrder()
    {
        var folder = ScenarioFolder.Of(
                SuccessionScenario.Json(),
                (
                    "people/east.json",
                    """
                    {
                      "characters": [ { "id": "king", "name": "The king", "faction": "realm" } ],
                      "companies": [ { "id": "court", "name": "The court", "members": ["heir", "king"], "at": "ashford" } ]
                    }
                    """),
                ("people/west.json", """{ "characters": [ { "id": "heir", "name": "The heir", "faction": "realm" } ] }"""),
                ("factions.json", """{ "factions": [ { "id": "realm", "name": "The realm", "disposition": 100, "leader": "heir" } ] }"""))
            .With("map.json", TestScenario.TravelMap);

        Assert.Equal(["king", "heir"], folder.Load().Faction(SuccessionScenario.Realm).Members);

        var e = Assert.Throws<ScenarioException>(() => folder.Replace("people/west.json", "\"realm\"", "\"horde\"").Load());

        Assert.Contains("people/west.json: characters[0].faction names 'horde', which is not one of the scenario's factions.", e.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The slices' factions list their members and the invented world's characters name their factions. Each golden run
    /// plays the same with its scenario written the other way.
    /// </summary>
    [Theory]
    [MemberData(nameof(GoldenRuns))]
    public void AGoldenRunPlaysTheSameWhicheverWayItsScenarioSaysWhoIsInWhichFaction(string file)
    {
        var golden = GoldenRun.Named(file);
        string path = Path.GetFullPath(golden.ScenarioPath);
        string text = WrittenTheOtherWay(File.ReadAllText(path));

        var scenario = ScenarioFile.Parse(path, read => Path.GetFullPath(read) == path ? text : File.ReadAllText(read));

        Assert.Equal(golden.Chronicle, Run.Complete(scenario, golden.Seed, golden.Fate).Chronicle.ToText());
    }

    [Theory]
    [InlineData("\"id\": \"horde\", ", "\"id\": \"horde\", \"members\": [\"villain\"], ", "characters[0].faction is given, and so is factions[1].members")]
    [InlineData("\"id\": \"woods\", ", "\"id\": \"woods\", \"members\": [], ", "characters[0].faction is given, and so is factions[2].members")]
    public void AScenarioWhereCharactersNameTheirFactionsAndAFactionListsItsMembersIsRejectedNamingBothFields(string valid, string invalid, string expected)
    {
        var e = Assert.Throws<ScenarioException>(() => SuccessionScenario.Load(Replaced(Json, (valid, invalid))));

        Assert.Contains($"scenario.json' is not valid: {expected}, but a scenario uses one or the other throughout.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFactionWithoutMembersWhereAnotherListsItsOwnIsRejectedWithItsLocation()
    {
        string json = Replaced(SuccessionScenario.Json(), ("\"members\": [\"warden\"], \"leader\": \"warden\"", "\"fixed\": false"));

        var e = Assert.Throws<ScenarioException>(() => SuccessionScenario.Load(json));

        Assert.Contains("scenario.json' is not valid: factions[2].members is needed, because factions[0] has its own.", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"The nephew\", \"faction\": \"realm\"", "\"The nephew\", \"faction\": \"stranger\"", "characters[1].faction names 'stranger', which is not one of the scenario's factions.")]
    [InlineData("\"The nephew\", \"faction\": \"realm\"", "\"The nephew\", \"faction\": \"\"", "characters[1].faction names '', which is not one of the scenario's factions.")]
    [InlineData("\"leader\": \"king\"", "\"leader\": \"warden\"", "factions[0].leader names 'warden', who is not a member of the faction 'realm'.")]
    [InlineData("[\"heir\", \"nephew\"]", "[\"heir\", \"villain\"]", "factions[0].succession[1] names 'villain', who is not a member of the faction 'realm'.")]
    [InlineData("\"The nephew\", \"faction\": \"realm\"", "\"The nephew\"", "factions[0].succession[1] names 'nephew', who is not a member of the faction 'realm'.")]
    [InlineData(
        "\"The nephew\", \"faction\": \"realm\"", "\"The nephew\", \"faction\": \"realm\", \"disposition\": 5",
        "characters[1].disposition is only for a character in no faction, but 'nephew' shares the dispositions of the faction 'realm'.")]
    public void AnInvalidMainFactionOrALeaderOfAnotherFactionIsRejectedWithItsLocation(string valid, string invalid, string expected)
    {
        var e = Assert.Throws<ScenarioException>(() => SuccessionScenario.Load(Replaced(Json, (valid, invalid))));

        Assert.Contains($"scenario.json' is not valid: {expected}", e.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The scenario file <paramref name="json"/> with its factions' members as characters' factions, or its characters'
    /// factions as their factions' members.
    /// </summary>
    private static string WrittenTheOtherWay(string json)
    {
        var scenario = JsonNode.Parse(json)!.AsObject();
        var factions = scenario["factions"]!.AsArray().Select(f => f!.AsObject()).ToList();
        var characters = scenario["characters"]!.AsArray().ToDictionary(c => c!["id"]!.GetValue<string>(), c => c!.AsObject(), StringComparer.Ordinal);
        bool listed = factions.Exists(f => f.ContainsKey("members"));
        foreach (var faction in factions)
        {
            string id = faction["id"]!.GetValue<string>();
            if (listed)
            {
                foreach (var member in faction["members"]!.AsArray())
                {
                    characters[member!.GetValue<string>()]["faction"] = id;
                }

                Assert.True(faction.Remove("members"));
            }
            else
            {
                var members = characters.Where(c => c.Value["faction"]?.GetValue<string>() == id).ToList();
                faction["members"] = new JsonArray([.. members.Select(c => (JsonNode)c.Key)]);
                members.ForEach(c => c.Value.Remove("faction"));
            }
        }

        return scenario.ToJsonString();
    }

    private static string Replaced(string json, params (string What, string With)[] changes) =>
        changes.Aggregate(json, (text, change) => TestScenario.Replace(text, change.What, change.With));
}
