using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Encounters;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Endings;

/// <summary>
/// End conditions on the war (spec "End conditions"): a place owned by a faction or a side, and all of a faction's
/// armies broken. Like every end condition they add to the ending rule and are checked before it, and armies never
/// count towards the ending rule (ADR-0003). The scenarios are <see cref="Armies.ArmyScenario"/>s.
/// </summary>
public class ArmyEndConditionTests
{
    private const string BrookendFalls =
        """{ "kind": "ownedBy", "id": "brookend-falls", "place": "brookend", "faction": "east", "template": "{date}: {place} falls to {faction}." },""";

    private const string EastBroken =
        """{ "kind": "armiesBroken", "id": "east-broken", "faction": "east", "template": "{date}: {faction} have no army left." },""";

    [Theory]
    [InlineData(BrookendFalls)]
    [InlineData("""{ "kind": "ownedBy", "id": "brookend-falls", "place": "brookend", "side": "evil", "template": "{date}: {place} falls to {faction}." },""")]
    public void APlaceOwnedByEndConditionEndsTheRunOnceTheFactionOrSideNamedOwnsThePlace(string ends)
    {
        // The raiders take two days over the 1.5 travel days from Ashford to Brookend.
        var run = Run.Start(
            Load(Json(armies: [Army("raiders", "east", "ashford", goes: "brookend")], places: [Place("brookend", owner: "west")], ends: ends)),
            seed: 1);

        run.SimulateTick();
        Assert.False(run.IsOver);

        run.SimulateTick();
        Assert.Equal(("brookend-falls", 1), (run.EndedBy, run.Tick));
        Assert.Equal(
            [
                "24 September 3018: The raiders take Brookend for The East. [west, east]",
                "24 September 3018: Brookend falls to The East. [west, east, hillfolk]",
            ],
            run.Chronicle.Entries.TakeLast(2).Select(Known));
    }

    [Theory]
    [InlineData(0, 0, Broken.Destroyed, "The raiders are destroyed at Brookend.")]
    [InlineData(50, 50, Broken.Routed, "The raiders break and scatter at Brookend.")]
    public void AnArmiesBrokenEndConditionEndsTheRunOnceTheFactionsLastArmyIsDestroyedOrRouted(
        double breakThreshold, double routThreshold, Broken how, string gone)
    {
        // Without noise, at a casualty rate of 0.5, the guard (1000) inflict 500 on the raiders (300 or 600) in the first
        // round, and fall to 70 morale or more themselves.
        int raiders = breakThreshold == 0 ? 300 : 600;
        var run = Run.Start(
            Load(Json(
                armies: [Army("guard", "west", "brookend", strength: 1000, morale: 100), Army("raiders", "east", "brookend", strength: raiders, morale: 100)],
                battles: BattleSection(casualtyRate: 0.5, noise: 0, breakThreshold: breakThreshold, routThreshold: routThreshold),
                ends: EastBroken)),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(("east-broken", 0), (run.EndedBy, run.Tick));
        Assert.Equal([("raiders", "east", "brookend", how, 0)], run.BrokenArmies.Select(b => (b.Army, b.Faction, b.Place, b.How, b.Tick)));
        Assert.Contains($"23 September 3018: {gone} [west, east]", run.Chronicle.Entries.Select(Known));
        Assert.Equal("23 September 3018: The East have no army left. [west, east, hillfolk]", Known(run.Chronicle.Entries[^1]));
    }

    [Fact]
    public void AFactionIsNotBrokenWhileAnyOfItsArmiesRemainsEvenOneThatRetreated()
    {
        // The raiders break and fall back towards Coldwell, and the reserve stand at Dunmere.
        var withReserve = Run.Start(
            Load(Json(
                armies:
                [
                    Army("guard", "west", "brookend", strength: 1000, morale: 100),
                    Army("raiders", "east", "brookend", strength: 300, morale: 100),
                    Army("reserve", "east", "dunmere"),
                ],
                battles: BattleSection(casualtyRate: 0.5, noise: 0),
                ends: EastBroken)),
            seed: 1);
        var retreating = Run.Start(
            Load(Json(
                armies: [Army("guard", "west", "brookend", strength: 1000, morale: 100), Army("raiders", "east", "brookend", strength: 600, morale: 100)],
                battles: BattleSection(casualtyRate: 0.5, noise: 0, breakThreshold: 30, routThreshold: 10),
                ends: EastBroken)),
            seed: 1);

        withReserve.SimulateTicks(3);
        retreating.SimulateTicks(3);

        Assert.Equal(["guard", "reserve"], withReserve.Armies.Select(a => a.Id));
        Assert.Equal(["guard", "raiders"], retreating.Armies.Select(a => a.Id));
        Assert.Equal([("raiders", "east", "brookend", Broken.Retreated, 0)], retreating.BrokenArmies.Select(b => (b.Army, b.Faction, b.Place, b.How, b.Tick)));
        Assert.False(withReserve.IsOver);
        Assert.False(retreating.IsOver);
    }

    [Fact]
    public void AFactionThatHasNotYetFieldedAnArmyIsNotBroken()
    {
        // The East's only army is added by an anchor on 25 September.
        string json = TestScenario.WithAnchors(
                Json(armies: [Army("guard", "west", "ashford")], ends: EastBroken),
                EffectScenario.Anchor(
                    "muster",
                    $$"""{ "kind": "addArmy", "army": {{Army("raiders", "east", "dunmere")}} }""",
                    """{ "kind": "dateWindow", "from": "25 September 3018" }"""))
            .Replace("\"start\": \"{date}: the run starts.\",", "\"start\": \"{date}: the run starts.\", \"armyAppears\": \"{date}: {army} appear at {place}.\", \"effectSkipped\": \"{date}: {anchor} passes {subject} by.\",", StringComparison.Ordinal);
        var run = Run.Start(Load(json), seed: 1);

        run.SimulateTicks(4);

        Assert.False(run.IsOver);
        Assert.Equal(["guard", "raiders"], run.Armies.Select(a => a.Id));
    }

    [Fact]
    public void EndConditionsAreCheckedInTheOrderTheScenarioListsThemBeforeTheEndingRule()
    {
        // On the first day the guard take Brookend for the West and destroy the raiders, so both conditions hold.
        string westHolds = """{ "kind": "ownedBy", "id": "west-holds", "place": "brookend", "side": "good", "template": "{date}: {place} is held by {faction}." },""";
        string[] armies = [Army("guard", "west", "brookend", strength: 1000, morale: 100), Army("raiders", "east", "brookend", strength: 300, morale: 100)];
        string battles = BattleSection(casualtyRate: 0.5, noise: 0);

        var holdsFirst = Run.Complete(Load(Json(armies: armies, battles: battles, ends: westHolds + EastBroken)), seed: 1);
        var brokenFirst = Run.Complete(Load(Json(armies: armies, battles: battles, ends: EastBroken + westHolds)), seed: 1);

        Assert.Equal(("west-holds", 0), (holdsFirst.EndedBy, holdsFirst.Tick));
        Assert.Equal("23 September 3018: Brookend is held by The West.", holdsFirst.Chronicle.Entries[^1].Text);
        Assert.Equal(("east-broken", 0), (brokenFirst.EndedBy, brokenFirst.Tick));
    }

    [Fact]
    public void ASideWithArmiesButNoActiveCharacterStillFalls()
    {
        // The rider takes the hopelessly outfought walker at Ashford nearly always (EndingRuleTests), while a host of the
        // travellers, far stronger than anything the hunters field, stands at Dunmere throughout.
        string json = EndingScenario.Json(
            walker: new Stats(Prowess: 1, Stealth: 1, Perception: 1),
            rider: new Stats(Prowess: 10, Stealth: 10, Perception: 10),
            lengths: "\"lastStandDays\": 3,");
        var without = EndingScenario.Load(json);
        var with = EndingScenario.Load(WithArmy(json, Army("host", "travellers", "dunmere", strength: 50000)));
        int fell = 0;

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var plain = Run.Complete(without, seed);
            var run = Run.Complete(with, seed);

            Assert.Equal((plain.EndedBy, plain.Tick), (run.EndedBy, run.Tick));
            Assert.Equal(["host"], run.Armies.Select(a => a.Id));
            fell += run.EndedBy == EndingRule.EvilWins ? 1 : 0;
        }

        Assert.True(fell >= 8, $"The travellers fell in only {fell} of 10 runs.");
    }

    /// <summary>Adds <paramref name="army"/> to an <see cref="EndingScenario"/>, with the templates armies need.</summary>
    private static string WithArmy(string json, string army) =>
        json
            .Replace(
                "\"start\": \"{date}: the run starts.\",",
                """
                "start": "{date}: the run starts.",
                    "armyDeparture": "{date}: {army} march from {from} for {to}.",
                    "armyArrival": "{date}: {army} arrive at {place}.",
                    "battleBegins": "{date}: battle is joined at {place}.",
                    "battleEnds": "{date}: the battle at {place} ends.",
                    "armyDestroyed": "{date}: {army} are destroyed at {place}.",
                    "armyRetreats": "{date}: {army} fall back from {from} to {to}.",
                    "armyRouts": "{date}: {army} break and scatter at {place}.",
                    "killedInBattle": "{date}: {character} falls fighting {army} at {place}.",
                    "takenInBattle": "{date}: {character} is taken by {army} at {place}.",
                    "armySightingAtPlace": "{date}: {searcher} sight {army} at {place}.",
                    "armySightingOnRoute": "{date}: {searcher} sight {army} between {from} and {to}.",
                    "placeCaptured": "{date}: {army} take {place} for {faction}.",
                """,
                StringComparison.Ordinal)
            .Replace("\"endingRule\": {", $"\"armies\": [ {army} ], \"endingRule\": {{", StringComparison.Ordinal);

    private static string Known(Core.Chronicles.ChronicleEntry entry) => $"{entry.Text} [{string.Join(", ", entry.KnownTo)}]";
}
