using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Factions.SuccessionScenario;

namespace LotrTactics.Tests.Factions;

/// <summary>
/// A faction's leader changes only when they are killed or leave Middle-earth: then the next character in its line of
/// succession who is alive and still in Middle-earth takes over (spec "Faction leaders"). The scenarios are
/// <see cref="SuccessionScenario"/>s: the realm is led by the king, then the heir, then the nephew.
/// </summary>
public class SuccessionTests
{
    private static readonly string[] EveryFaction = [Realm, Horde, Woods];

    [Fact]
    public void AKilledLeaderIsSucceededByTheNextInLineWithAnEntryKnownToEveryFaction()
    {
        var run = Run.Start(Load(Json(), TestScenario.On("25 September 3018", "regicide", Kill("king"))), seed: 1);
        run.SimulateTick();
        run.SimulateTick();
        Assert.Equal("king", run.LeaderOf(Realm));

        run.SimulateTick();

        Assert.Equal("heir", run.LeaderOf(Realm));
        Assert.Equal([new Succession(2, Realm, "king", "heir")], run.Successions);
        Assert.Equal(
            [
                new ChronicleEntry(2, "25 September 3018", "25 September 3018: regicide fires.") { KnownTo = [Realm, Horde], Kind = "anchor" },
                new ChronicleEntry(2, "25 September 3018", "25 September 3018: The king is killed by The raiders.") { KnownTo = [Realm, Horde], Kind = "killed" },
                new ChronicleEntry(2, "25 September 3018", "25 September 3018: The heir now leads The realm.") { KnownTo = EveryFaction, Kind = "succession" },
            ],
            run.Chronicle.Entries.Skip(1));
    }

    [Fact]
    public void ALeaderWhoLeavesMiddleEarthIsSucceeded()
    {
        var run = Run.Complete(Load(Json(), TestScenario.On("25 September 3018", "sailing", Leave("king"))), seed: 1);

        Assert.Equal("heir", run.LeaderOf(Realm));
        Assert.Equal([new Succession(2, Realm, "king", "heir")], run.Successions);
        Assert.Equal("25 September 3018: The heir now leads The realm.", run.Chronicle.Entries[3].Text);
    }

    [Fact]
    public void TheLeadershipSkipsThoseInLineWhoAreKilledOrHaveLeftMiddleEarth()
    {
        // The heir sails first, then the king is killed: the nephew takes over.
        var run = Run.Complete(
            Load(Json(), TestScenario.On("24 September 3018", "sailing", Leave("heir")), TestScenario.On("26 September 3018", "regicide", Kill("king"))),
            seed: 1);

        Assert.Equal("nephew", run.LeaderOf(Realm));
        Assert.Equal([new Succession(3, Realm, "king", "nephew")], run.Successions);
    }

    [Fact]
    public void ALeaderAndTheNextInLineKilledOnTheSameDayAreSucceededOnceByTheOneAfter()
    {
        var run = Run.Complete(Load(Json(), TestScenario.On("25 September 3018", "massacre", Kill("king"), Kill("heir"))), seed: 1);

        Assert.Equal("nephew", run.LeaderOf(Realm));
        Assert.Equal([new Succession(2, Realm, "king", "nephew")], run.Successions);
        Assert.Single(run.Chronicle.Entries, e => e.Kind == "succession");
    }

    [Fact]
    public void ASuccessorWhoFallsInTurnIsSucceededByTheNextInLine()
    {
        var run = Run.Complete(
            Load(Json(), TestScenario.On("24 September 3018", "regicide", Kill("king")), TestScenario.On("26 September 3018", "second blow", Kill("heir"))),
            seed: 1);

        Assert.Equal("nephew", run.LeaderOf(Realm));
        Assert.Equal([new Succession(1, Realm, "king", "heir"), new Succession(3, Realm, "heir", "nephew")], run.Successions);
        Assert.Equal(
            ["24 September 3018: The heir now leads The realm.", "26 September 3018: The nephew now leads The realm."],
            run.Chronicle.Entries.Where(e => e.Kind == "succession").Select(e => e.Text));
    }

    [Fact]
    public void ACharacterInLineWhoFallsBeforeTheLeaderDoesIsNoSuccession()
    {
        var run = Run.Complete(Load(Json(), TestScenario.On("24 September 3018", "ambush", Kill("heir"))), seed: 1);

        Assert.Equal("king", run.LeaderOf(Realm));
        Assert.Empty(run.Successions);
    }

    [Theory]
    [InlineData("""{ "kind": "changeState", "character": "king", "state": "subdued", "byCompanyOf": "villain" }""", "subdued")]
    [InlineData("""{ "kind": "changeState", "character": "king", "state": "corrupted", "side": "evil" }""", "corrupted")]
    [InlineData("""{ "kind": "changeState", "character": "king", "state": "gaveUp" }""", "given up in despair")]
    public void ALeaderWhoIsCapturedCorruptedOrHasGivenUpInDespairStaysTheLeader(string effect, string because)
    {
        var run = Run.Complete(Load(Json(), TestScenario.On("24 September 3018", "fall", effect)), seed: 1);

        Assert.True(run.LeaderOf(Realm) == "king", $"The king, {because}, should still lead the realm.");
        Assert.Empty(run.Successions);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Kind == "succession");
    }

    [Fact]
    public void AFactionWhoseLineRunsOutHasNoLeaderAndNoSuccessionEntry()
    {
        var run = Run.Complete(Load(Json(), TestScenario.On("24 September 3018", "fall of the warden", Kill("warden"))), seed: 1);

        Assert.Null(run.LeaderOf(Woods));
        Assert.Empty(run.Successions);
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Kind == "succession");
    }

    [Fact]
    public void AFactionWhoseLastInLineFallsHasNoLeaderFromThenOn()
    {
        var run = Run.Start(
            Load(Json(), TestScenario.On("24 September 3018", "massacre", Kill("king"), Kill("heir")), TestScenario.On("26 September 3018", "last blow", Leave("nephew"))),
            seed: 1);
        for (int day = 0; day < 4; day++)
        {
            run.SimulateTick();
        }

        Assert.Null(run.LeaderOf(Realm));
        Assert.Equal([new Succession(1, Realm, "king", "nephew")], run.Successions);
        Assert.Equal("villain", run.LeaderOf(Horde));
    }
}
