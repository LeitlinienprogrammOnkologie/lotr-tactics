using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.Armies.ArmyScenario;
using static LotrTactics.Tests.Armies.LeaderScenario;
using static LotrTactics.Tests.Battles.RetreatAndRoutTests;
using static LotrTactics.Tests.Scenarios.ThreeSides;

namespace LotrTactics.Tests.Factions;

/// <summary>
/// The hostility between sides changes during a run (spec "Sides and hostility"): an anchor makes two sides hostile or
/// ends their hostility, and everything that reads hostility reads it as it is now. Here the West stands for the realm
/// and the South for its allies, who are not hostile to each other at the start, and the East for the horde, hostile to
/// both (<see cref="ThreeSides"/>).
/// </summary>
public class HostilityChangeTests
{
    private static readonly Side Realm = new("realm", "the realm");

    private static readonly Side Ally = new("ally", "the allies");

    private static readonly Side Horde = new("horde", "the horde");

    [Fact]
    public void AnAnchorMakesTwoSidesHostileWithAnEntryKnownToEveryFaction()
    {
        var run = Run.Start(
            Load(War(), Anchor("falling-out", SetHostility("realm", "ally", hostile: true), day: 24)),
            seed: 1);

        run.SimulateTick();
        Assert.False(run.AreHostile(Realm, Ally));

        run.SimulateTick();

        Assert.True(run.AreHostile(Realm, Ally));
        Assert.True(run.AreHostile(Ally, Realm));
        Assert.Equal([Ally, Horde], run.HostileTo(Realm));
        Assert.Equal([new HostilityChange(1, Realm, Ally, Hostile: true)], run.HostilityChanges);
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, south, hillfolk]",
                "24 September 3018: falling-out fires. [west, east, south, hillfolk]",
                "24 September 3018: the realm and the allies fall out. [west, east, south, hillfolk]",
            ],
            KnownWithoutSightings(run));
    }

    [Fact]
    public void AnAnchorEndsTwoSidesHostilityWithAnEntryKnownToEveryFaction()
    {
        var run = Run.Start(Load(War(), Anchor("truce", SetHostility("horde", "realm", hostile: false))), seed: 1);

        run.SimulateTick();

        Assert.False(run.AreHostile(Realm, Horde));
        Assert.Equal([Ally], run.HostileTo(Horde));
        Assert.Empty(run.HostileTo(Realm));
        Assert.Equal([new HostilityChange(0, Horde, Realm, Hostile: false)], run.HostilityChanges);
        Assert.Contains("23 September 3018: the horde and the realm make peace. [west, east, south, hillfolk]", KnownWithoutSightings(run));
    }

    [Theory]
    [InlineData("realm", "ally", false, "the realm and the allies")]
    [InlineData("ally", "horde", true, "the allies and the horde")]
    public void MakingHostileOrAtPeaceTwoSidesThatAlreadyAreIsSkippedAndNoted(string side, string other, bool hostile, string subject)
    {
        var run = Run.Start(Load(War(), Anchor("pact", SetHostility(side, other, hostile))), seed: 1);

        run.SimulateTick();

        Assert.Empty(run.HostilityChanges);
        Assert.Equal([$"{side},{other}"], run.SkippedEffects.Select(s => s.Subject));
        Assert.Contains($"23 September 3018: the pact passes {subject} by.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void AnAnchorOnHostilitySeesItAsItStandsWhenConsideredSoALaterAnchorInTheSameRollSeesAChange()
    {
        var run = Run.Start(
            Load(
                War(),
                Anchor("friends", "", preconditions: Hostility("realm", "ally", hostile: false)),
                Anchor("falling-out", SetHostility("realm", "ally", hostile: true)),
                Anchor("feud", "", preconditions: Hostility("ally", "realm", hostile: true)),
                Anchor("still-friends", "", preconditions: Hostility("realm", "ally", hostile: false)),
                Anchor("old-foes", "", preconditions: Hostility("realm", "horde", hostile: true))),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(
            [
                new Core.Anchors.AnchorRoll("friends", 0, 1, Fired: true),
                new Core.Anchors.AnchorRoll("falling-out", 0, 1, Fired: true),
                new Core.Anchors.AnchorRoll("feud", 0, 1, Fired: true),
                new Core.Anchors.AnchorRoll("old-foes", 0, 1, Fired: true),
            ],
            run.AnchorRolls);
    }

    [Fact]
    public void ArmiesOfSidesMadeHostileAtTheEndOfADayJoinBattleTheNextDay()
    {
        var run = Run.Start(
            Load(
                War([Army("guard", "west", "ashford"), Army("spears", "south", "ashford")]),
                Anchor("falling-out", SetHostility("realm", "ally", hostile: true))),
            seed: 1);

        run.SimulateTick();
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("battle", StringComparison.Ordinal));

        run.SimulateTick();
        Assert.Contains("24 September 3018: battle is joined at Ashford.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void SidesMadeHostileDuringTheDayFightThatSameDay()
    {
        // The anchor needs the envoy at Ashford, so it rolls as the envoy's company stands there about to choose its way,
        // before the armies march and fight.
        var run = Run.Start(
            Load(
                War(
                    [Army("guard", "west", "ashford"), Army("spears", "south", "ashford")],
                    [new Person("envoy", "hillfolk", "ashford")]),
                Anchor(
                    "falling-out",
                    SetHostility("realm", "ally", hostile: true),
                    preconditions: """{ "kind": "atPlace", "characters": ["envoy"], "place": "ashford" }""")),
            seed: 1);

        run.SimulateTick();

        Assert.Contains("23 September 3018: battle is joined at Ashford.", run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ABattleEndsTheDaySidesMakePeaceAndIsFoughtNoMore()
    {
        var run = Run.Start(
            Load(
                War(
                    [Army("guard", "west", "ashford", strength: 2000), Army("horde", "east", "ashford", strength: 2000)],
                    battles: BattleSection(casualtyRate: 0.01, noise: 0)),
                Anchor("truce", SetHostility("realm", "horde", hostile: false), day: 24)),
            seed: 1);

        run.SimulateTicks(2);
        var afterTruce = run.Armies.Select(a => (a.Id, a.Strength, a.Morale)).ToList();
        Assert.Contains(
            run.Chronicle.Entries,
            e => e.Text.StartsWith("24 September 3018: the battle at Ashford ends after 2 days;", StringComparison.Ordinal));

        run.SimulateTicks(2);

        Assert.Equal(afterTruce, run.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("battle is joined", StringComparison.Ordinal));
    }

    [Fact]
    public void CompanionsOfSidesMadeHostileTodayPartAtTheEndOfTheDayAndTheCompanyKeepsThoseWhoComeFirst()
    {
        // The captain of the realm leads the band, with a spearman of the allies and a guide of the neutral hillfolk.
        // Once the realm and the allies fall out, the spearman leaves alone, and the guide may stay with anyone.
        var run = Run.Start(
            Load(
                War(people: [
                    new Person("captain", "west", "ashford", Company: "band"),
                    new Person("spearman", "south", "ashford", Company: "band"),
                    new Person("guide", "hillfolk", "ashford", Company: "band")],
                    southMembers: "spearman"),
                Anchor("falling-out", SetHostility("realm", "ally", hostile: true), day: 24)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal([["captain", "spearman", "guide"]], run.Companies.Select(c => c.Members));

        run.SimulateTick();

        Assert.Equal([("band", new[] { "captain", "guide" }), ("spearman", new[] { "spearman" })], run.Companies.Select(c => (c.Id, c.Members.ToArray())));
        Assert.Equal(new Core.Maps.AtPlace("ashford"), run.Companies[1].Position);
    }

    [Fact]
    public void WhenTheFirstInACompanyIsOfTheSideMadeHostileTheOthersLeave()
    {
        var run = Run.Start(
            Load(
                War(people: [
                    new Person("spearman", "south", "ashford", Company: "band"),
                    new Person("captain", "west", "ashford", Company: "band"),
                    new Person("sergeant", "west", "ashford", Company: "band")],
                    southMembers: "spearman"),
                Anchor("falling-out", SetHostility("realm", "ally", hostile: true))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [("band", new[] { "spearman" }), ("captain", new[] { "captain" }), ("sergeant", new[] { "sergeant" })],
            run.Companies.Select(c => (c.Id, c.Members.ToArray())));
    }

    [Fact]
    public void ACorruptedCompanionLeavesOnceTheSideTheySwitchedToIsMadeHostile()
    {
        // The turncoat of the hillfolk is corrupted to the allies' side on the first day and joins the captain of the
        // realm on the second. Once the realm and the allies fall out, the turncoat, who comes after the captain, leaves.
        var run = Run.Start(
            Load(
                War(people: [new Person("captain", "west", "ashford", Company: "band"), new Person("turncoat", "hillfolk", "ashford")]),
                Anchor("whispers", """{ "kind": "changeState", "character": "turncoat", "state": "corrupted", "side": "ally" }"""),
                Anchor("meeting", """{ "kind": "joinCompany", "character": "turncoat", "companyOf": "captain" }""", day: 24),
                Anchor("falling-out", SetHostility("realm", "ally", hostile: true), day: 25)),
            seed: 1);

        run.SimulateTicks(2);
        Assert.Equal([["captain", "turncoat"]], run.Companies.Select(c => c.Members));

        run.SimulateTick();

        Assert.Equal(["captain", "turncoat"], run.Companies.Select(c => Assert.Single(c.Members)));
        Assert.Equal((CharacterState.Corrupted, Ally), (run.StateOf("turncoat"), run.SideOf("turncoat")));
    }

    [Theory]
    [InlineData(true, CharacterState.Active)]
    [InlineData(false, CharacterState.Subdued)]
    public void ACaptiveWalksFreeOnceTheirCaptorsSideIsNoLongerHostileToTheirs(bool peace, CharacterState expected)
    {
        // The captain of the realm takes the raider of the horde on the first day. The raider (stealth 1) has little hope
        // of slipping away from the captain (perception 10), but once the realm and the horde make peace at the end of the
        // second day, no captor of theirs is hostile any more, and they walk free on the third.
        var run = Run.Start(
            Load(
                War(people: [new Person("captain", "west", "ashford", Prowess: 10), new Person("raider", "east", "ashford", Stealth: 1)]),
                Anchor("ambush", """{ "kind": "changeState", "character": "raider", "state": "subdued", "byCompanyOf": "captain" }"""),
                Anchor("truce", peace ? SetHostility("realm", "horde", hostile: false) : "", day: 24)),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(expected, run.StateOf("raider"));
        if (peace)
        {
            Assert.Contains("25 September 3018: The raider gets away from The captain.", run.Chronicle.Entries.Select(e => e.Text));
        }
    }

    [Theory]
    [InlineData(false, "on the way to ashford")]
    [InlineData(true, "on the way to coldwell")]
    public void AnArmyNoLongerFearsAnArmyOfASideItMadePeaceWith(bool peace, string expected)
    {
        // The realm's scout at Coldwell sights the horde's great host there on the first day. The realm's vanguard,
        // marching from Ashford for Coldwell, learns of it at Brookend on the second day and turns back, unless the realm
        // and the horde made peace at the end of the first.
        var run = Run.Start(
            Load(
                War(
                    [Army("vanguard", "west", "ashford", strength: 100, goes: "coldwell"), Army("host", "east", "coldwell", strength: 1000)],
                    [new Person("scout", "west", "coldwell", Prowess: 10, Stealth: 10)],
                    places: [Place("ashford", owner: "west", fortifications: 3)]),
                Anchor("truce", peace ? SetHostility("realm", "horde", hostile: false) : "")),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Contains("host", run.BeliefsOf("west").Armies.Keys);
        Assert.Equal(expected, Where(run.Armies.Single(a => a.Id == "vanguard")));
    }

    [Fact]
    public void AMoveTowardASideMovesAwayFromTheSidesHostileToItNow()
    {
        // Toward the moon by 10: before the sun and the moon fall out, that lowers only the storm; after, the sun too.
        var run = Run.Start(
            Sway.SwayScenario.Load(
                WithHostilityTemplates(Sway.ThreeSideScenario.Json()),
                Anchor("first", Sway.ThreeSideScenario.ShiftToward(Sway.SwayScenario.Woodfolk, "moon", 10)),
                Anchor("falling-out", SetHostility("sun", "moon", hostile: true)),
                Anchor("second", Sway.ThreeSideScenario.ShiftToward(Sway.SwayScenario.Woodfolk, "moon", 10))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal((-10, 20, -20), Sway.ThreeSideScenario.Leaning(run, Sway.SwayScenario.Woodfolk));
    }

    /// <summary>The three sides' war (<see cref="ThreeSides.Armies"/>), with <paramref name="armies"/> and <paramref name="people"/>, and the hostility templates.</summary>
    private static string War(string[]? armies = null, Person[]? people = null, string? battles = null, string[]? places = null, params string[] southMembers) =>
        WithHostilityTemplates(ThreeSides.Armies(JsonWithPeople(armies ?? [], people ?? [], battles: battles, places: places), southMembers));

    /// <summary>An anchor that always fires, on <paramref name="day"/> September 3018 unless <paramref name="preconditions"/> say otherwise.</summary>
    private static string Anchor(string id, string effects, int day = 23, string? preconditions = null) =>
        Runs.EffectScenario.Anchor(id, effects, preconditions ?? $$"""{ "kind": "dateWindow", "from": "{{day}} September 3018", "to": "{{day}} September 3018" }""");
}
