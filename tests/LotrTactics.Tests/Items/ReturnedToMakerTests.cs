using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;

namespace LotrTactics.Tests.Items;

/// <summary>
/// An item that comes back to its maker strengthens the armies of the maker's faction once, and while the maker holds it,
/// the hope of every character on a side hostile to theirs falls each day (design §5, spec "Items"). In these
/// <see cref="ArmyScenario"/>s the smith, of the East, made the seal and is at Coldwell, and the keeper, of the West, is
/// at Dunmere. Nobody has a goal, so items move only as an anchor says.
/// </summary>
public class ReturnedToMakerTests
{
    [Fact]
    public void TheFirstTimeTheMakerHoldsItAgainTheArmiesOfTheirFactionGainStrengthAndMorale()
    {
        // The guard is of the West. The host's morale can't go above 100.
        var run = Start(
            holder: "keeper",
            [Army("guard", "west", "dunmere", morale: 80), Army("raiders", "east", "coldwell", strength: 300, morale: 60), Army("host", "east", "ashford", morale: 95)],
            Give("25 September 3018", to: "smith"));
        run.SimulateTicks(2);

        Assert.Equal([1000, 300, 1000], run.Armies.Select(a => a.Strength));

        run.SimulateTicks(1);

        Assert.Equal([("guard", 1000, 80.0), ("raiders", 500, 75.0), ("host", 1200, 100.0)], run.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        Assert.Equal([new ItemReturn(2, "seal", "smith")], run.ItemReturns);
        Assert.Equal(
            [
                "25 September 3018: to-smith fires. [east]",
                "25 September 3018: The smith takes the seal from The keeper. [east]",
                "25 September 3018: The smith holds the seal once more. [east]",
            ],
            run.Chronicle.Entries.Where(e => e.Tick == 2).Select(EncounterTests.Known));
    }

    [Fact]
    public void ASecondReturnGivesTheArmiesNothingMore()
    {
        var run = Start(
            holder: "keeper",
            [Army("host", "east", "ashford", morale: 50)],
            Give("23 September 3018", to: "smith"),
            Give("24 September 3018", to: "keeper"),
            TestScenario.On("25 September 3018", "again", TransferTo("smith")));

        run.SimulateTicks(5);

        Assert.Equal(("smith", 3), (run.HolderOf("seal"), run.ItemTransfers.Count));
        Assert.Equal([new ItemReturn(0, "seal", "smith")], run.ItemReturns);
        Assert.Equal([(1200, 65.0)], run.Armies.Select(a => (a.Strength, a.Morale)));
        Assert.Single(run.Chronicle.Entries, e => e.Kind == "returnedToMaker");
    }

    [Fact]
    public void AMakerWhoHoldsItFromTheStartGetsNothingUntilTheyHaveLostItAndHoldItAgain()
    {
        var run = Start(
            holder: "smith",
            [Army("host", "east", "ashford", morale: 50)],
            Give("24 September 3018", to: "keeper"),
            Give("26 September 3018", to: "smith"));

        run.SimulateTicks(3);
        Assert.Empty(run.ItemReturns);
        Assert.Equal([(1000, 50.0)], run.Armies.Select(a => (a.Strength, a.Morale)));
        Assert.Equal(100, run.PoolsOf("keeper").Hope);

        run.SimulateTicks(1);
        Assert.Equal([new ItemReturn(3, "seal", "smith")], run.ItemReturns);
        Assert.Equal([(1200, 65.0)], run.Armies.Select(a => (a.Strength, a.Morale)));
    }

    [Fact]
    public void AMakerWhoTakesItInAnEncounterHasItBackThatDayBeforeTheAnchorsRoll()
    {
        // The rider made the trinket and falls upon the walker, who carries it.
        string json = EncounterScenario.Json(walker: new Stats(Prowess: 1, Stealth: 1), rider: new Stats(Prowess: 10, Perception: 10));
        json = ItemScenario.WithItems(
            json,
            """{ "id": "trinket", "name": "the trinket", "holder": "walker", "maker": "rider", "effects": [ { "kind": "returnedToMaker", "strengthBy": 1 } ] }""");
        var run = Run.Start(Load(WithReturnTemplate(json), EffectScenario.Anchor("omen", effects: "")), seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [
                "23 September 3018: The rider takes the trinket from The walker.",
                "23 September 3018: The rider holds the trinket once more.",
                "23 September 3018: omen fires.",
            ],
            run.Chronicle.Entries.Select(e => e.Text).TakeLast(3));
    }

    [Fact]
    public void WhileTheMakerHoldsItTheHopeOfThoseOnSidesHostileToTheirsFallsEachDay()
    {
        // The smith has it from the evening of the first day to that of the third, and again from that of the fourth. The
        // day's item effects come before the anchors, so the keeper, of the West, loses 4 on the second and third days and
        // from the fifth on. The smith is of the East, and the shepherd, of the hillfolk, is neutral.
        var run = Start(
            holder: "keeper",
            armies: [],
            [Person("shepherd", "hillfolk", "dunmere")],
            Give("23 September 3018", to: "smith"),
            Give("25 September 3018", to: "keeper"),
            TestScenario.On("26 September 3018", "again", TransferTo("smith")));

        var hopes = new List<double>();
        for (int day = 0; day < 6; day++)
        {
            run.SimulateTick();
            hopes.Add(run.PoolsOf("keeper").Hope);
        }

        Assert.Equal([100, 96, 92, 92, 88, 84], hopes);
        Assert.Equal((100, 100), (run.PoolsOf("smith").Hope, run.PoolsOf("shepherd").Hope));
    }

    [Fact]
    public void TheHopeOfAHostileCharacterThatRunsOutThisWayMakesThemGiveUpThatDay()
    {
        var run = Start(
            holder: "keeper",
            armies: [],
            [Person("shepherd", "hillfolk", "dunmere")],
            Give("23 September 3018", to: "smith"),
            TestScenario.On("23 September 3018", "grief", """{ "kind": "adjustPool", "character": "keeper", "pool": "hope", "by": -93 }"""));

        run.SimulateTicks(2);
        Assert.Equal((CharacterState.Active, 3), (run.StateOf("keeper"), run.PoolsOf("keeper").Hope));
        run.SimulateTicks(1);

        Assert.Equal([new StateChange(2, "keeper", CharacterState.Active, CharacterState.GaveUp)], run.StateChanges);
        Assert.Contains("25 September 3018: The keeper gives up.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void HostilityIsReadAsItStandsThatDay()
    {
        // The smith is of the horde, hostile at first to the realm (the keeper) and the allies (the captain). On the second
        // day the allies make peace with the horde, and on the fourth the realm does.
        string json = WithSeal("keeper", [], [Person("captain", "south", "dunmere")]);
        json = ThreeSides.WithHostilityTemplates(ThreeSides.Armies(json, "captain"));
        var run = Run.Start(
            Load(
                json,
                Give("23 September 3018", to: "smith"),
                TestScenario.On("24 September 3018", "truce", ThreeSides.SetHostility("ally", "horde", hostile: false)),
                TestScenario.On("26 September 3018", "peace", ThreeSides.SetHostility("realm", "horde", hostile: false))),
            seed: 1);

        run.SimulateTicks(3);
        Assert.Equal((92, 96), (run.PoolsOf("keeper").Hope, run.PoolsOf("captain").Hope));
        run.SimulateTicks(3);
        Assert.Equal((88, 96), (run.PoolsOf("keeper").Hope, run.PoolsOf("captain").Hope));
    }

    [Fact]
    public void ACharacterIsOnTheSideTheyAreOnThatDayAndAKilledOneOrAKilledMakerIsPastIt()
    {
        // The turncoat, of the West, is corrupted to the East on the second day, so only that day costs him hope, and the
        // sentry is killed that day. The smith dies on the third, and no one takes the seal from him.
        var run = Start(
            holder: "keeper",
            armies: [],
            [Person("turncoat", "west", "ashford"), Person("sentry", "west", "brookend")],
            Give("23 September 3018", to: "smith"),
            TestScenario.On(
                "24 September 3018",
                "turning",
                """{ "kind": "changeState", "character": "turncoat", "state": "corrupted", "side": "evil" }""",
                """{ "kind": "changeState", "character": "sentry", "state": "killed", "byCompanyOf": "smith" }"""),
            TestScenario.On("25 September 3018", "end", """{ "kind": "changeState", "character": "smith", "state": "killed", "byCompanyOf": "turncoat" }"""));

        run.SimulateTicks(6);

        Assert.Equal("smith", run.HolderOf("seal"));
        Assert.Equal((92, 96, 96), (run.PoolsOf("keeper").Hope, run.PoolsOf("turncoat").Hope, run.PoolsOf("sentry").Hope));
    }

    /// <summary>
    /// A run with <paramref name="armies"/> and <paramref name="anchors"/>, where <paramref name="holder"/> starts with the
    /// seal, which gives the maker's armies 200 strength and 15 morale each, and drains 4 hope a day.
    /// </summary>
    private static Run Start(string holder, string[] armies, params string[] anchors) => Start(holder, armies, [], anchors);

    /// <summary>The same, with <paramref name="others"/> besides the keeper and the smith.</summary>
    private static Run Start(string holder, string[] armies, Person[] others, params string[] anchors) =>
        Run.Start(Load(WithSeal(holder, armies, others), anchors), seed: 1);

    private static string WithSeal(string holder, string[] armies, Person[] others) =>
        WithReturnTemplate(ItemScenario.WithItems(
            JsonWithPeople(armies, [Person("keeper", "west", "dunmere"), Person("smith", "east", "coldwell"), .. others]),
            $$"""
            { "id": "seal", "name": "the seal", "holder": "{{holder}}", "maker": "smith",
              "effects": [ { "kind": "returnedToMaker", "strengthBy": 200, "moraleBy": 15, "hopeDrainPerDay": 4 } ] }
            """));

    private static Person Person(string id, string faction, string at) => new(id, faction, at);

    private static string WithReturnTemplate(string json) =>
        TestScenario.Replace(json, "\"templates\": {", "\"templates\": {\n    \"returnedToMaker\": \"{date}: {holder} holds {item} once more.\",");

    /// <summary>An anchor that takes the seal from its holder for <paramref name="to"/> on <paramref name="date"/>.</summary>
    private static string Give(string date, string to) => TestScenario.On(date, $"to-{to}", TransferTo(to));

    private static string TransferTo(string character) =>
        $$"""{ "kind": "transferItem", "item": "seal", "to": "{{character}}", "byForce": true }""";
}
