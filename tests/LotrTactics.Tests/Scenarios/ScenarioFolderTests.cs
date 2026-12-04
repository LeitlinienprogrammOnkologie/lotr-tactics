using System.Text.RegularExpressions;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Build;
using LotrTactics.Tests.InventedWorld;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.Scenarios;

/// <summary>
/// A scenario in a folder (spec "Scenarios in folders", design §2): its scenario.json lists its other files in order, and
/// they are read with it as one scenario.
/// </summary>
public class ScenarioFolderTests
{
    /// <summary>
    /// A small world on <see cref="TestScenario.TravelMap"/>: one file for each of two peoples, with their faction,
    /// characters, company, item, place and army, and one for each of two arcs.
    /// </summary>
    private static ScenarioFolder Folder { get; } = ScenarioFolder.Of(
            TestScenario.Replace(
                ArmyScenario.Json(),
                "\"templates\": {",
                "\"templates\": { \"effectSkipped\": \"{date}: {anchor} skips {subject}.\", \"armyAppears\": \"{date}: {army} appear at {place}.\", \"itemTaken\": \"{date}: {holder} takes {item} from {character}.\","),
            (
                "people/east.json",
                $$"""
                {
                  "factions": [ { "id": "east", "name": "The East", "members": ["warden"], "disposition": -100 } ],
                  "characters": [ { "id": "warden", "name": "The warden" } ],
                  "companies": [ { "id": "wardens", "name": "The wardens", "members": ["warden"], "at": "coldwell" } ],
                  "items": [ { "id": "horn", "name": "the horn", "holder": "warden" } ],
                  "places": [ { "place": "coldwell", "owner": "east" } ],
                  "armies": [ {{ArmyScenario.Army("raiders", "east", "coldwell", goes: "coldwell")}} ]
                }
                """),
            (
                "people/west.json",
                $$"""
                {
                  "factions": [
                    { "id": "west", "name": "The West", "members": ["walker", "friend"], "disposition": 100 },
                    { "id": "hillfolk", "name": "The Hillfolk", "members": [] }
                  ],
                  "characters": [ { "id": "walker", "name": "The walker" }, { "id": "friend", "name": "The friend" } ],
                  "companies": [
                    { "id": "walkers", "name": "The walkers", "members": ["walker"], "at": "ashford" },
                    { "id": "friends", "name": "The friends", "members": ["friend"], "at": "ashford" }
                  ],
                  "items": [ { "id": "lamp", "name": "the lamp", "holder": "walker" }, { "id": "map", "name": "the map", "holder": "friend" } ],
                  "places": [ { "place": "ashford", "owner": "west" }, { "place": "brookend", "owner": "west" } ],
                  "armies": [ {{ArmyScenario.Army("riders", "west", "ashford")}}, {{ArmyScenario.Army("bowmen", "west", "brookend")}} ]
                }
                """),
            (
                "arcs/muster.json",
                $$"""
                {
                  "arc": "The muster",
                  "anchors": [ {{EffectScenario.Anchor("muster", $$"""{ "kind": "addArmy", "army": {{ArmyScenario.Army("reserve", "west", "brookend")}} }""")}} ]
                }
                """),
            (
                "arcs/road.json",
                $$"""
                {
                  "arc": "The road",
                  "anchors": [
                    {{EffectScenario.Anchor("parting", """{ "kind": "leaveCompany", "character": "friend" }""")}},
                    {{EffectScenario.Anchor("meeting", """{ "kind": "moveCharacter", "character": "friend", "place": "ashford" }""")}}
                  ]
                }
                """))
        .With("map.json", TestScenario.TravelMap);

    [Fact]
    public void TheListedFilesAreReadInOrderAsOneScenario()
    {
        var scenario = Folder.Load();

        Assert.Equal(["east", "west", "hillfolk"], scenario.Factions.Select(f => f.Id));
        Assert.Equal(["warden", "walker", "friend"], scenario.Characters.Select(c => c.Id));
        Assert.Equal(["wardens", "walkers", "friends"], scenario.Companies.Select(c => c.Id));
        Assert.Equal(["horn", "lamp", "map"], scenario.Items.Select(i => i.Id));
        Assert.Equal(["coldwell", "ashford", "brookend"], scenario.Places.Select(p => p.Place));
        Assert.Equal(["raiders", "riders", "bowmen"], scenario.Armies.Select(a => a.Id));
        Assert.Equal(["muster", "parting", "meeting"], scenario.Anchors.Select(a => a.Id));
    }

    [Fact]
    public void AnAnchorBelongsToTheArcItsFileNames()
    {
        Assert.Equal([("muster", "The muster"), ("parting", "The road"), ("meeting", "The road")], Folder.Load().Anchors.Select(a => (a.Id, a.Arc)));
    }

    [Fact]
    public void TheAnchorsOfASingleFileScenarioBelongToNoArc()
    {
        var scenario = EffectScenario.Load(EffectScenario.Json(), EffectScenario.Anchor("omen", ""));

        Assert.Null(Assert.Single(scenario.Anchors).Arc);
    }

    [Fact]
    public void AnAnchorMayFollowOneOfAnotherArc()
    {
        var folder = Folder.Replace("arcs/muster.json", "\"id\": \"muster\",", "\"id\": \"muster\", \"follows\": \"meeting\",");

        Assert.Equal("meeting", folder.Load().Anchors[0].Follows);
    }

    [Theory]
    [InlineData("\"arc\": \"The road\",", "")]
    [InlineData("\"arc\": \"The road\"", "\"arc\": \" \"")]
    public void AFileWithAnchorsMustNameTheirArc(string what, string with)
    {
        var e = Assert.Throws<ScenarioException>(() => Folder.Replace("arcs/road.json", what, with).Load());

        Assert.Contains("arcs/road.json: arc is needed, because the file has anchors.", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("people/west.json", "\"members\": []", "\"members\": [\"nobody\"]", "people/west.json: factions[1].members names 'nobody'")]
    [InlineData("people/west.json", "\"name\": \"The friend\"", "\"name\": \"The friend\", \"disposition\": 5", "people/west.json: characters[1].disposition is only for")]
    [InlineData("people/west.json", "\"name\": \"The friend\"", "\"name\": \"The friend\", \"faction\": \"west\"", "people/west.json: characters[1].faction is given, and so is people/east.json: factions[0].members")]
    [InlineData("people/west.json", "[\"friend\"], \"at\": \"ashford\"", "[\"friend\"], \"at\": \"nowhere\"", "people/west.json: companies[1].at names 'nowhere'")]
    [InlineData("people/west.json", "\"members\": [\"friend\"]", "\"members\": [\"warden\"]", "people/west.json: companies[1].members names 'warden'")]
    [InlineData("people/west.json", "\"holder\": \"friend\"", "\"holder\": \"nobody\"", "people/west.json: items[1].holder names 'nobody'")]
    [InlineData("people/west.json", "\"holder\": \"friend\"", "\"holder\": \"friend\", \"effects\": [ { \"kind\": \"restrictedDestruction\", \"place\": \"nowhere\" } ]", "people/west.json: items[1].effects[0].place names 'nowhere'")]
    [InlineData("people/west.json", "\"brookend\", \"owner\": \"west\"", "\"brookend\", \"owner\": \"north\"", "people/west.json: places[1].owner names 'north'")]
    [InlineData("people/west.json", "\"at\": \"brookend\"", "\"at\": \"nowhere\"", "people/west.json: armies[1].at names 'nowhere'")]
    [InlineData("people/east.json", "\"kind\": \"reachPlace\"", "\"kind\": \"capturePlace\"", "people/east.json: armies[0].goals[0].place names 'coldwell'")]
    [InlineData("arcs/road.json", "\"place\": \"ashford\"", "\"place\": \"nowhere\"", "arcs/road.json: anchors[1].effects[0].place names 'nowhere'")]
    [InlineData("arcs/muster.json", "\"preconditions\": [", "\"preconditions\": [ { \"kind\": \"itemDestruction\", \"item\": \"crown\", \"destroyed\": true },", "arcs/muster.json: anchors[0].preconditions[0].item names 'crown'")]
    [InlineData("arcs/road.json", "\"id\": \"meeting\",", "\"id\": \"meeting\", \"follows\": \"farewell\",", "arcs/road.json: anchors[1].follows names 'farewell'")]
    [InlineData("arcs/road.json", "\"id\": \"meeting\",", "\"id\": \"meeting\", \"follows\": \"meeting\",", "arcs/road.json: anchors[1].follows goes round in a circle")]
    [InlineData("scenario.json", "\"endConditions\":", "\"fate\": { \"budget\": 1, \"odds\": { \"perPoint\": 2, \"limit\": 4, \"early\": { \"days\": 30, \"factor\": 1.5 }, \"withdrawal\": { \"returns\": 0.5 } } }, \"endConditions\":", "arcs/muster.json: anchors[0].source is needed")]
    [InlineData("scenario.json", "\"armyAppears\"", "\"armyRemoved\"", "templates.armyAppears is needed, because of arcs/muster.json: anchors[0].effects[0].")]
    public void AnErrorNamesTheListedFileAndTheListsPlaceInIt(string file, string what, string with, string expected)
    {
        var e = Assert.Throws<ScenarioException>(() => Folder.Replace(file, what, with).Load());

        Assert.StartsWith($"The scenario file '{ScenarioFolder.ScenarioPath}' is not valid: {expected}", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACharacterInNoCompanyIsNamedWithTheirFile()
    {
        var folder = Folder.Replace("people/west.json", "\"members\": [\"friend\"]", "\"members\": [\"walker\"]")
            .Replace("people/west.json", "{ \"id\": \"walkers\", \"name\": \"The walkers\", \"members\": [\"walker\"], \"at\": \"ashford\" },", "");

        var e = Assert.Throws<ScenarioException>(() => folder.Load());

        Assert.Contains("people/west.json: The character 'friend' is in no company.", e.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// An index into one of the scenario's whole lists is no index into a listed file, so the loader asks the list where an
    /// element is written, and never writes the place itself.
    /// </summary>
    [Fact]
    public void TheLoaderNeverWritesThePlaceOfAListsElementItself()
    {
        var written = new Regex(@"(?<![\w.])(factions|characters|companies|items|places|armies|anchors)\[\{", RegexOptions.CultureInvariant);
        string[] files = Directory.GetFiles(RepoPaths.At("src", "LotrTactics.Core", "Scenarios"), "ScenarioFile*.cs");

        Assert.NotEmpty(files);
        Assert.Empty(files.SelectMany(file => File.ReadLines(file).Where(line => written.IsMatch(line)).Select(line => $"{Path.GetFileName(file)}: {line.Trim()}")));
    }

    [Theory]
    [InlineData("people/west.json", "\"id\": \"hillfolk\"", "\"id\": \"east\"", "people/west.json: factions[1].id", "people/east.json: factions[0]")]
    [InlineData("people/west.json", "{ \"id\": \"friend\"", "{ \"id\": \"warden\"", "people/west.json: characters[1].id", "people/east.json: characters[0]")]
    [InlineData("people/west.json", "\"id\": \"friends\"", "\"id\": \"wardens\"", "people/west.json: companies[1].id", "people/east.json: companies[0]")]
    [InlineData("people/west.json", "\"id\": \"map\"", "\"id\": \"horn\"", "people/west.json: items[1].id", "people/east.json: items[0]")]
    [InlineData("people/west.json", "\"id\": \"bowmen\"", "\"id\": \"raiders\"", "people/west.json: armies[1].id", "people/east.json: armies[0]")]
    [InlineData("people/west.json", "\"id\": \"bowmen\"", "\"id\": \"wardens\"", "people/west.json: armies[1].id", "people/east.json: companies[0]")]
    [InlineData("arcs/road.json", "\"id\": \"meeting\"", "\"id\": \"muster\"", "arcs/road.json: anchors[1].id", "arcs/muster.json: anchors[0]")]
    [InlineData("arcs/muster.json", "\"id\": \"reserve\"", "\"id\": \"riders\"", "arcs/muster.json: anchors[0].effects[0].army.id", "people/west.json: armies[0]")]
    [InlineData("arcs/muster.json", "\"id\": \"reserve\"", "\"id\": \"friends\"", "arcs/muster.json: anchors[0].effects[0].army.id", "people/west.json: companies[1]")]
    public void AnIdDefinedInTwoFilesIsAnErrorNamingBoth(string file, string what, string with, string expectedPlace, string expectedFirst)
    {
        var e = Assert.Throws<ScenarioException>(() => Folder.Replace(file, what, with).Load());

        Assert.Contains($"{expectedPlace} must be present and unique, but is '", e.Message, StringComparison.Ordinal);
        Assert.EndsWith($"'. {expectedFirst} has it already.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void APlaceListedInTwoFilesIsAnErrorNamingBoth()
    {
        var e = Assert.Throws<ScenarioException>(() => Folder.Replace("people/west.json", "\"brookend\", \"owner\"", "\"coldwell\", \"owner\"").Load());

        Assert.Contains(
            "people/west.json: places[1].place names 'coldwell', which is already listed at people/east.json: places[0].", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheScenarioFilesOwnListsComeBeforeTheListedFiles()
    {
        var folder = Folder.Replace(
            "scenario.json", "\"endConditions\":", $$"""
            "characters": [ { "id": "loner", "name": "The loner" } ],
            "companies": [ { "id": "alone", "name": "The loner alone", "members": ["loner"], "at": "dunmere" } ],
            "anchors": [ {{EffectScenario.Anchor("omen", "")}} ],
            "endConditions":
            """);

        var scenario = folder.Load();

        Assert.Equal(["loner", "warden", "walker", "friend"], scenario.Characters.Select(c => c.Id));
        Assert.Equal([("omen", null), ("muster", "The muster")], scenario.Anchors.Take(2).Select(a => (a.Id, a.Arc)));
    }

    [Fact]
    public void AListedFileTheReaderDoesNotHaveIsNamed()
    {
        var e = Assert.Throws<ScenarioException>(() => Folder.Replace("scenario.json", "\"people/west.json\"", "\"people/north.json\"").Load());

        Assert.Equal($"Could not find the scenario file '{Path.GetFullPath("folder-test/people/north.json")}'.", e.Message);
    }

    [Theory]
    [InlineData("\"anchors\": [", "\"anchors\": ", "")]
    [InlineData("\"anchors\": [", "\"fate\": { \"budget\": 1 }, \"anchors\": [", "fate")]
    [InlineData("\"anchors\": [", "\"files\": [], \"anchors\": [", "files")]
    public void AListedFileThatIsNotJsonOrHoldsMoreThanTheListsIsNamed(string what, string with, string expected)
    {
        var e = Assert.Throws<ScenarioException>(() => Folder.Replace("arcs/road.json", what, with).Load());

        Assert.StartsWith($"The scenario file '{Path.GetFullPath("folder-test/arcs/road.json")}' is not valid: ", e.Message, StringComparison.Ordinal);
        Assert.Contains(expected, e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("people/east.json")]
    [InlineData("./people/east.json")]
    public void AFileListedTwiceIsAnError(string again)
    {
        var e = Assert.Throws<ScenarioException>(() => Folder.Replace("scenario.json", "\"people/west.json\"", $"\"{again}\"").Load());

        Assert.Contains($"files[1] names '{again}', which files[0] names already.", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AListedFolderIsALoadErrorThatNamesIt()
    {
        // The scenario is read from disk, as the command line reads it, and a folder is no file to read.
        var directory = Directory.CreateTempSubdirectory("lotr-tactics-test-");
        try
        {
            ScenarioFolder.Split(EmberWar.ScenarioPath).Replace("scenario.json", "\"characters/1.json\"", "\"characters\"").WriteTo(directory.FullName);

            var e = Assert.Throws<ScenarioException>(() => ScenarioFile.Load(Path.Combine(directory.FullName, "scenario.json")));

            Assert.StartsWith($"Could not read the file '{Path.Combine(directory.FullName, "characters")}': ", e.Message, StringComparison.Ordinal);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void TheReaderIsAskedForTheScenarioThenForTheFilesItsTextReferencesInOrder()
    {
        var asked = new List<string>();

        ScenarioFile.Parse(ScenarioFolder.ScenarioPath, path =>
        {
            asked.Add(path);
            return Folder.Read(path);
        });

        Assert.Equal(
            [
                Path.GetFullPath(TestScenario.ShireCalendar),
                .. new[] { "map.json", "people/east.json", "people/west.json", "arcs/muster.json", "arcs/road.json" }
                    .Select(file => Path.GetFullPath("folder-test/" + file)),
            ],
            ScenarioFile.References(ScenarioFolder.ScenarioPath, Folder.Texts["scenario.json"]));
        Assert.Equal([ScenarioFolder.ScenarioPath, .. ScenarioFile.References(ScenarioFolder.ScenarioPath, Folder.Texts["scenario.json"])], asked);
    }
}
