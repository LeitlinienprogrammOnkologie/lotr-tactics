using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using static LotrTactics.Tests.Sway.EnvoyScenario;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// Each day an active envoy is at the place where the leader of the faction they would sway is, they make a persuasion
/// contest, and a win moves the faction towards their side by the scenario's envoy shift (design §8, spec "Envoys"). The
/// scenarios are <see cref="EnvoyScenario"/>s, whose contests are steep enough that ratings 5 or more points apart settle
/// them over a range of seeds; the woodfolk, led by the elder at Dunmere, start neutral at +40.
/// </summary>
public class EnvoyContestTests
{
    [Fact]
    public void AnEnvoyFarMorePersuasiveThanTheResistanceMovesANeutralFactionAcrossSixtyAndOnlyTheChangeOfSideIsAnEntry()
    {
        var scenario = Load(Json([new Member("herald", West, "dunmere", Persuasion: 10, Sways: Woodfolk)], resistance: 1));
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.Equal([new SideChange(3, Woodfolk, Side.Neutral, TestSides.Good)], run.SideChanges);
            Assert.Equal(80, run.DispositionOf(Woodfolk));
            Assert.Equal(
                ["23 September 3018: the run starts.", "26 September 3018: The Woodfolk join the good side.", "30 September 3018: the deadline passes."],
                run.Chronicle.Entries.Where(e => e.Kind != "sightingAtPlace").Select(e => e.Text));
        }
    }

    [Fact]
    public void AnEnvoyOfTheEvilSideMovesTheFactionTowardsEvil()
    {
        var scenario = Load(Json([new Member("whisperer", East, "dunmere", Persuasion: 10, Sways: Woodfolk)], woodfolk: -40, resistance: 1));
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.Equal([new SideChange(3, Woodfolk, Side.Neutral, TestSides.Evil)], run.SideChanges);
            Assert.Equal(-80, run.DispositionOf(Woodfolk));
        }
    }

    [Fact]
    public void AnEnvoyMakesNoContestUntilTheyReachTheLeader()
    {
        // From Ashford the herald reaches the elder at Dunmere on the evening of 25 September, three days out.
        var run = Run.Start(Load(Json([new Member("herald", West, "ashford", Persuasion: 10, Sways: Woodfolk)], resistance: 1)), seed: 1);

        var dispositions = new List<int>();
        for (int day = 0; day < 5; day++)
        {
            run.SimulateTick();
            dispositions.Add(run.DispositionOf(Woodfolk));
        }

        Assert.Equal([40, 40, 45, 50, 55], dispositions);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(12)]
    [InlineData(0)]
    public void AWinMovesTheFactionByTheScenariosEnvoyShift(int shift)
    {
        var run = Run.Start(Load(Json([new Member("herald", West, "dunmere", Persuasion: 10, Sways: Woodfolk)], resistance: 1, sway: $"\"envoyShift\": {shift}")), seed: 1);

        run.SimulateTick();

        Assert.Equal(40 + shift, run.DispositionOf(Woodfolk));
    }

    [Theory]
    [InlineData(6, 10, 1, 80)] // the rival argues back in place of the woodfolk's resistance, which would have won
    [InlineData(5, 1, 10, 40)] // the stronger rival blocks a sway that the resistance could not
    public void ARivalOfTheOtherSideThereIsContestedInsteadOfTheResistance(int heraldPersuasion, int resistance, int rivalPersuasion, int disposition)
    {
        var scenario = Load(Json(
            [
                new Member("herald", West, "dunmere", Persuasion: heraldPersuasion, Sways: Woodfolk),
                new Member("whisperer", East, "dunmere", Persuasion: rivalPersuasion),
            ],
            resistance: resistance));
        for (ulong seed = 1; seed <= 20; seed++)
        {
            Assert.Equal(disposition, Run.Complete(scenario, seed).DispositionOf(Woodfolk));
        }
    }

    [Theory]
    [InlineData(Woodfolk, "dunmere", null)] // a neutral is on neither side
    [InlineData(West, "dunmere", null)] // a companion is on the envoy's own side
    [InlineData(East, "coldwell", null)] // a rival elsewhere is not there to argue
    [InlineData(East, "dunmere", "subdued")] // a subdued rival does not act
    public void OnlyThoseOfTheOpposedSideWhoActThereArgueBack(string faction, string at, string? state)
    {
        string[] anchors = state is null
            ? []
            : [SwayScenario.Anchor("capture", $$"""{ "kind": "changeState", "character": "other", "state": "{{state}}", "byCompanyOf": "elder" }""")];
        var scenario = Load(
            Json(
                [
                    new Member("herald", West, "dunmere", Persuasion: 5, Sways: Woodfolk),
                    new Member("other", faction, at, Persuasion: 10),
                ],
                resistance: 1),
            anchors);
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            Assert.Equal(45, run.DispositionOf(Woodfolk));
        }
    }

    [Fact]
    public void SomeoneOfAnotherSideNotHostileToTheEnvoysDoesNotArgueBack()
    {
        // The other, far more persuasive than the herald, is of the east. With its side and the west's hostile they would
        // block the herald; at peace they are no rival, and the herald argues against the woodfolk's resistance.
        var scenario = Load(TestSides.AtPeace(Json(
            [
                new Member("herald", West, "dunmere", Persuasion: 5, Sways: Woodfolk),
                new Member("other", East, "dunmere", Persuasion: 10),
            ],
            resistance: 1)));
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            Assert.Equal(45, run.DispositionOf(Woodfolk));
        }
    }

    [Fact]
    public void ASubduedEnvoyMakesNoContest()
    {
        // The elder takes the herald on the first evening, before the envoys argue.
        var scenario = Load(
            Json([new Member("herald", West, "dunmere", Persuasion: 10, Sways: Woodfolk)], resistance: 1),
            SwayScenario.Anchor("capture", """{ "kind": "changeState", "character": "herald", "state": "subdued", "byCompanyOf": "elder" }"""));
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();

            Assert.Equal(40, run.DispositionOf(Woodfolk));
        }
    }

    [Fact]
    public void TwoEnvoysOfOneSideEachContest()
    {
        var scenario = Load(Json(
            [
                new Member("herald", West, "dunmere", Persuasion: 10, Sways: Woodfolk),
                new Member("squire", West, "dunmere", Persuasion: 10, Sways: Woodfolk),
            ],
            resistance: 1));
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            run.SimulateTick();

            Assert.Equal(60, run.DispositionOf(Woodfolk));
            Assert.Equal([new SideChange(1, Woodfolk, Side.Neutral, TestSides.Good)], run.SideChanges);
        }
    }

    [Fact]
    public void ANeutralEnvoyMakesNoContest()
    {
        // A woodfolk druid at Ashford would sway the West, but argues for no side.
        var scenario = Load(Json([new Member("druid", Woodfolk, "ashford", Persuasion: 10, Sways: West)], resistance: 1));
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(scenario, seed);

            Assert.Equal([80, -80, 40], scenario.Factions.Select(f => run.DispositionOf(f.Id)));
        }
    }

    [Fact]
    public void AnEnvoysContestsDependOnlyOnTheEnvoyTheFactionAndTheDay()
    {
        // An even contest goes either way. A whisperer arguing with the warden at Ashford, and the herald's goal to sway
        // the East besides, never change how the herald's contests with the woodfolk go.
        var alone = Load(Json([new Member("herald", West, "dunmere", Sways: Woodfolk)]));
        var withOthers = Load(Json(
            [
                new Member("herald", West, "dunmere", Sways: Woodfolk, Goals: SwayGoal(East, weight: 0.01)),
                new Member("whisperer", East, "ashford", Persuasion: 7, Sways: West),
            ]));
        var outcomes = new List<int>();
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(alone, seed);
            var other = Run.Complete(withOthers, seed);

            Assert.Equal(run.DispositionOf(Woodfolk), other.DispositionOf(Woodfolk));
            Assert.Equal(run.SideChanges, other.SideChanges.Where(c => c.Faction == Woodfolk));
            Assert.Equal(run.DispositionOf(Woodfolk), Run.Complete(alone, seed).DispositionOf(Woodfolk));
            outcomes.Add(run.DispositionOf(Woodfolk));
        }

        Assert.True(outcomes.Distinct().Count() > 2, $"The herald's contests went the same way on every seed: {string.Join(", ", outcomes)}.");
        Assert.All(outcomes, d => Assert.InRange(d, 40, 80));
    }
}
