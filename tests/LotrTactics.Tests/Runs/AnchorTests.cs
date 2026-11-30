using System.Globalization;
using LotrTactics.Core.Anchors;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Runs;

/// <summary>
/// Anchors (design §4, ADR-0001): canonical events that roll once their preconditions hold, fire with a probability
/// drawn from the keyed random source, and then apply their effects. The scenarios are on
/// <see cref="TestScenario.TravelMap"/>: the walkers (the walker and the friend) start at Ashford, and the loner waits
/// alone at Dunmere, three days' walk away.
/// </summary>
public class AnchorTests
{
    /// <summary>Both the walker and the loner are at Dunmere.</summary>
    private const string WalkerMeetsLoner =
        """{ "kind": "atPlace", "characters": ["walker", "loner"], "place": "dunmere" }""";

    [Fact]
    public void AnAnchorWhosePreconditionsHoldFiresAndWritesItsEntry()
    {
        var run = Run.Complete(Scenario(walkerGoes: "dunmere", Anchor("meeting", 1, WalkerMeetsLoner)), seed: 1);

        Assert.Equal(
            [
                "25 September 3018: The walkers arrive at Dunmere.",
                "25 September 3018: meeting fires.",
                "25 September 3018: The walker has reached Dunmere.",
            ],
            run.Chronicle.Entries.TakeLast(3).Select(e => e.Text));
        Assert.Equal([new AnchorRoll("meeting", Tick: 2, Probability: 1, Fired: true)], run.AnchorRolls);
    }

    [Fact]
    public void AnAnchorNeverRollsWhileItsPreconditionsDoNotHold()
    {
        var run = Run.Complete(Scenario(walkerGoes: "coldwell", Anchor("meeting", 1, WalkerMeetsLoner)), seed: 1);

        Assert.Empty(run.AnchorRolls);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("meeting", StringComparison.Ordinal));
    }

    [Fact]
    public void AnAnchorRollsOnlyOnceAndFiresAtMostOnceWhileItsPreconditionsKeepHolding()
    {
        var run = Run.Complete(ScenarioToTheDeadline(walkerGoes: "dunmere", Anchor("meeting", 1, WalkerMeetsLoner)), seed: 1);

        Assert.Equal("deadline", run.EndedBy);
        Assert.Equal([new AnchorRoll("meeting", Tick: 2, Probability: 1, Fired: true)], run.AnchorRolls);
        Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("meeting fires", StringComparison.Ordinal));
    }

    [Fact]
    public void ARollThatDoesNotFireWritesNothingAndIsNotRolledAgain()
    {
        var run = Run.Complete(ScenarioToTheDeadline(walkerGoes: "dunmere", Anchor("meeting", 0, WalkerMeetsLoner)), seed: 1);

        Assert.Equal([new AnchorRoll("meeting", Tick: 2, Probability: 0, Fired: false)], run.AnchorRolls);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("meeting", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0.3)]
    [InlineData(0.8)]
    public void AcrossSeedsAnAnchorFiresAtItsProbability(double probability)
    {
        var scenario = Scenario(walkerGoes: "dunmere", Anchor("meeting", probability, WalkerMeetsLoner));

        var rolls = Seeds.Select(seed => Assert.Single(Run.Complete(scenario, seed).AnchorRolls)).ToList();

        double rate = rolls.Count(r => r.Fired) / (double)rolls.Count;
        Assert.InRange(rate, probability - 0.05, probability + 0.05);
    }

    [Fact]
    public void TheSameSeedAlwaysGivesTheSameOutcome()
    {
        var scenario = Scenario(walkerGoes: "dunmere", Anchor("meeting", 0.5, WalkerMeetsLoner));

        foreach (ulong seed in Seeds.Take(50))
        {
            var first = Run.Complete(scenario, seed);
            var second = Run.Complete(scenario, seed);

            Assert.Equal(first.AnchorRolls, second.AnchorRolls);
            Assert.Equal(first.Chronicle.ToText(), second.Chronicle.ToText());
        }
    }

    [Fact]
    public void AnAnchorMeetsTheSameDrawWhicheverTickItRollsOn()
    {
        const string walkerAtBrookend = """{ "kind": "atPlace", "characters": ["walker"], "place": "brookend" }""";
        var early = Scenario(walkerGoes: "coldwell", Anchor("meeting", 0.5, walkerAtBrookend));
        var late = Scenario(walkerGoes: "dunmere", Anchor("meeting", 0.5, WalkerMeetsLoner));

        var earlyRolls = Seeds.Take(200).Select(seed => Assert.Single(Run.Complete(early, seed).AnchorRolls)).ToList();
        var lateRolls = Seeds.Take(200).Select(seed => Assert.Single(Run.Complete(late, seed).AnchorRolls)).ToList();

        Assert.All(earlyRolls, r => Assert.Equal(1, r.Tick));
        Assert.All(lateRolls, r => Assert.Equal(2, r.Tick));
        Assert.Equal(earlyRolls.Select(r => r.Fired), lateRolls.Select(r => r.Fired));
        Assert.Contains(earlyRolls, r => r.Fired);
        Assert.Contains(earlyRolls, r => !r.Fired);
    }

    [Fact]
    public void AnAnchorAtAPlaceTakesEffectWhileTheCompanyIsThereBeforeItTravelsOn()
    {
        // The walkers make for Coldwell. They come to Brookend half way through 24 September with half a day left, which
        // is when the anchor rolls: it sends the walker back to Ashford, so they set out for Ashford from Brookend that
        // same day, rather than first going on towards Coldwell.
        const string walkerAtBrookend = """{ "kind": "atPlace", "characters": ["walker"], "place": "brookend" }""";
        const string turnBack = """{ "kind": "rewriteGoals", "character": "walker", "goals": [ { "kind": "reachPlace", "place": "ashford", "weight": 1 } ] }""";

        var run = Run.Start(Load(TestScenario.TravelJson(walkerGoes: "coldwell", withLoner: true), [Anchor("turning", 1, walkerAtBrookend, turnBack)]), seed: 1);
        run.SimulateTicks(2);

        Assert.Equal([new AnchorRoll("turning", Tick: 1, Probability: 1, Fired: true)], run.AnchorRolls);
        Assert.Equal(
            [
                "24 September 3018: The walkers arrive at Brookend.",
                "24 September 3018: turning fires.",
                "24 September 3018: The walkers set out from Brookend for Ashford.",
            ],
            run.Chronicle.Entries.Where(e => e.Tick == 1).Select(e => e.Text));
    }

    [Fact]
    public void ACharacterWhoJoinsACompanyLeavesTheirOwnWhichIsGoneOnceEmpty()
    {
        const string lonerJoinsWalker = """{ "kind": "joinCompany", "character": "loner", "companyOf": "walker" }""";
        var run = Run.Complete(Scenario(walkerGoes: "dunmere", Anchor("meeting", 1, WalkerMeetsLoner, lonerJoinsWalker)), seed: 1);

        var company = Assert.Single(run.Companies);
        Assert.Equal(("walkers", "The walkers"), (company.Id, company.Name));
        Assert.Equal(["walker", "friend", "loner"], company.Members);
        Assert.Equal(new AtPlace("dunmere"), company.Position);
    }

    [Fact]
    public void ACharacterWhoLeavesACompanyTravelsOnAloneUnderTheirOwnName()
    {
        const string walkerAtBrookend = """{ "kind": "atPlace", "characters": ["walker"], "place": "brookend" }""";
        const string friendLeaves = """{ "kind": "leaveCompany", "character": "friend" }""";
        string json = TestScenario.TravelJson(walkerGoes: "brookend", friendGoes: "coldwell", withLoner: true);

        var run = Run.Start(Load(json, [Anchor("parting", 1, walkerAtBrookend, friendLeaves)]), seed: 1);
        for (int tick = 0; tick < 4; tick++)
        {
            run.SimulateTick();
        }

        Assert.Equal(
            [
                ("walkers", "The walkers", "walker", new AtPlace("brookend")),
                ("alone", "The loner alone", "loner", new AtPlace("dunmere")),
                ("friend", "The friend", "friend", (Position)new AtPlace("coldwell")),
            ],
            run.Companies.Select(c => (c.Id, c.Name, Assert.Single(c.Members), c.Position)));
        Assert.Equal(
            [
                "24 September 3018: The walkers arrive at Brookend.",
                "24 September 3018: parting fires.",
                "25 September 3018: The friend set out from Brookend for Coldwell.",
                "25 September 3018: The friend arrive at Coldwell.",
            ],
            run.Chronicle.Entries.TakeLast(4).Select(e => e.Text));
    }

    [Fact]
    public void ACompanyFormedByALeaverTakesAnIdNoOtherCompanyHas()
    {
        const string walkerAtBrookend = """{ "kind": "atPlace", "characters": ["walker"], "place": "brookend" }""";
        const string friendLeaves = """{ "kind": "leaveCompany", "character": "friend" }""";
        string json = TestScenario.TravelJson(walkerGoes: "brookend", withLoner: true)
            .Replace("\"id\": \"alone\"", "\"id\": \"friend\"", StringComparison.Ordinal);

        var run = Run.Complete(Load(json, [Anchor("parting", 1, walkerAtBrookend, friendLeaves)]), seed: 1);

        Assert.Equal(["walkers", "friend", "friend-2"], run.Companies.Select(c => c.Id));
        Assert.Equal(["friend"], run.Companies[2].Members);
    }

    [Fact]
    public void ACharacterAloneHasNoCompanyToLeave()
    {
        const string lonerLeaves = """{ "kind": "leaveCompany", "character": "loner" }""";

        var run = Run.Complete(Scenario(walkerGoes: "dunmere", Anchor("meeting", 1, WalkerMeetsLoner, lonerLeaves)), seed: 1);

        Assert.Equal(["walkers", "alone"], run.Companies.Select(c => c.Id));
    }

    [Fact]
    public void AMovedCharacterIsPutAtThePlaceLeavingTheirCompanyIfTheyWereNotAlone()
    {
        const string walkerAtBrookend = """{ "kind": "atPlace", "characters": ["walker"], "place": "brookend" }""";
        const string moves =
            """
            { "kind": "moveCharacter", "character": "loner", "place": "coldwell" },
            { "kind": "moveCharacter", "character": "friend", "place": "dunmere" }
            """;

        var run = Run.Complete(Scenario(walkerGoes: "brookend", Anchor("scattering", 1, walkerAtBrookend, moves)), seed: 1);

        Assert.Equal(
            [
                ("walkers", "walker", new AtPlace("brookend")),
                ("alone", "loner", new AtPlace("coldwell")),
                ("friend", "friend", (Position)new AtPlace("dunmere")),
            ],
            run.Companies.Select(c => (c.Id, Assert.Single(c.Members), c.Position)));
    }

    [Theory]
    [InlineData("\"from\": \"26 September 3018\", \"to\": \"28 September 3018\"", false, 3)]
    [InlineData("\"from\": \"26 September 3018\"", false, 3)]
    [InlineData("\"to\": \"24 September 3018\"", false, 0)]
    [InlineData("\"from\": \"23 September 3018\", \"to\": \"23 September 3018\"", false, 0)]
    [InlineData("\"from\": \"27 September 3018\", \"to\": \"30 September 3018\"", true, 4)]
    [InlineData("\"from\": \"20 September 3018\", \"to\": \"26 September 3018\"", true, 2)]
    [InlineData("\"to\": \"24 September 3018\"", true, null)]
    public void AnAnchorInADateWindowRollsOnTheFirstDayInItThatItsOtherPreconditionsHold(string window, bool atTheMeeting, int? tick)
    {
        string preconditions = $$"""{ "kind": "dateWindow", {{window}} }""" + (atTheMeeting ? $", {WalkerMeetsLoner}" : "");

        // The walker meets the loner at Dunmere on 25 September (tick 2) and stays there.
        var run = Run.Complete(ScenarioToTheDeadline(walkerGoes: "dunmere", Anchor("omen", 1, preconditions)), seed: 1);

        Assert.Equal(tick, run.AnchorRolls.SingleOrDefault()?.Tick);
    }

    [Theory]
    [InlineData(true, 1, "fired", 2)]
    [InlineData(true, 0, "fired", null)]
    [InlineData(false, 1, "fired", null)]
    [InlineData(true, 1, "notFired", null)]
    [InlineData(true, 0, "notFired", 2)]
    [InlineData(false, 1, "notFired", 2)]
    public void AnAnchorCanDependOnAnotherHavingFiredOrNot(bool firstCanRoll, double firstProbability, string kind, int? secondTick)
    {
        string first = Anchor(
            "first",
            firstProbability,
            firstCanRoll ? WalkerMeetsLoner : """{ "kind": "atPlace", "characters": ["walker"], "place": "coldwell" }""");
        string second = Anchor(
            "second",
            1,
            $$"""{ "kind": "{{kind}}", "anchor": "first" }, { "kind": "dateWindow", "from": "25 September 3018" }""");

        // The walker meets the loner at Dunmere on 25 September (tick 2); the walker never goes to Coldwell.
        var run = Run.Complete(ScenarioToTheDeadline(walkerGoes: "dunmere", first, second), seed: 1);

        Assert.Equal(secondTick, run.AnchorRolls.SingleOrDefault(r => r.Anchor == "second")?.Tick);
    }

    private static IEnumerable<ulong> Seeds => Enumerable.Range(1, 1000).Select(s => (ulong)s);

    private static string Anchor(string id, double probability, string preconditions, string effects = "") =>
        $$"""
        {
          "id": "{{id}}",
          "name": "The {{id}}",
          "probability": {{probability.ToString(CultureInfo.InvariantCulture)}},
          "preconditions": [ {{preconditions}} ],
          "effects": [ {{effects}} ],
          "template": "{date}: {{id}} fires."
        }
        """;

    /// <summary>
    /// A scenario on the travel map with the loner at Dunmere and <paramref name="anchors"/>. It ends when the walker
    /// reaches the place they are going to, or on 30 October 3018.
    /// </summary>
    private static Scenario Scenario(string walkerGoes, params string[] anchors) =>
        Load(TestScenario.TravelJson(walkerGoes, ends: TestScenario.Reaches("walker", walkerGoes) + ",", withLoner: true), anchors);

    /// <summary>As <see cref="Scenario"/>, but the run goes on until 30 October 3018.</summary>
    private static Scenario ScenarioToTheDeadline(string walkerGoes, params string[] anchors) =>
        Load(TestScenario.TravelJson(walkerGoes, withLoner: true), anchors);

    private static Scenario Load(string json, string[] anchors) =>
        TestScenario.Load(TestScenario.WithAnchors(json, anchors), TestScenario.TravelMap);
}
