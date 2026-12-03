using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Armies;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Sway.SideChangeScenario;
using Person = LotrTactics.Tests.Armies.LeaderScenario.Person;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// What a change of side does to characters (spec "What a change of side does"): they are on their faction's side as it
/// is now, unless they are corrupted, when they are on the side they switched to, recorded when they were corrupted.
/// Companions newly on opposite sides part ways, and captives whose captors no longer oppose them walk free. The
/// scenarios are <see cref="SideChangeScenario"/>s, whose shifts and changes of state come at the end of the day.
/// </summary>
public class SideChangeCharacterTests
{
    [Fact]
    public void ACorruptedCharacterStaysOnTheSideTheySwitchedToWhenTheirFactionChangesSideAndRedemptionReturnsThemToItsSideNow()
    {
        // The warden is corrupted to evil while the west is good, and serves the east. The west then falls
        // back to neutral, which leaves the warden evil, until redeemed back to the west's side as it is then.
        var run = Run.Start(
            Load(
                Json(people: [new Person("warden", "west", "ashford"), new Person("raider", "east", "coldwell")]),
                SwayScenario.Anchor("breaking", SwayScenario.Corrupt("warden", "evil"), day: 23),
                SwayScenario.Anchor("swaying", SwayScenario.Shift("west", -71), day: 24),
                SwayScenario.Anchor("healing", Restore("warden"), day: 25)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal((CharacterState.Corrupted, TestSides.Evil), (run.StateOf("warden"), run.SideOf("warden")));

        run.SimulateTick();
        Assert.Equal(Side.Neutral, run.SideOfFaction("west"));
        Assert.Equal(TestSides.Evil, run.SideOf("warden"));
        Assert.Equal("east", run.Snapshot().Characters.Single(c => c.Id == "warden").Faction);

        run.SimulateTick();
        Assert.Equal((CharacterState.Active, Side.Neutral), (run.StateOf("warden"), run.SideOf("warden")));
        Assert.Equal("west", run.Snapshot().Characters.Single(c => c.Id == "warden").Faction);
    }

    [Fact]
    public void ACharacterCorruptedToTheSideTheirFactionLeftServesTheFirstFactionOnIt()
    {
        // The west turns evil on the first day, and the warden is corrupted to good on the second: they serve the first
        // faction on it, the hillfolk.
        var run = Run.Start(
            Load(
                Json(people: [new Person("warden", "west", "ashford"), new Person("raider", "east", "coldwell")], hillfolk: 80),
                SwayScenario.Anchor("turning", SwayScenario.Shift("west", -160), day: 23),
                SwayScenario.Anchor("breaking", SwayScenario.Corrupt("warden", "good"), day: 24)),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal((TestSides.Evil, TestSides.Good), (run.SideOfFaction("west"), run.SideOf("warden")));
        Assert.Equal("hillfolk", run.Snapshot().Characters.Single(c => c.Id == "warden").Faction);
    }

    [Fact]
    public void ACharacterCorruptedToTheirOwnSideServesTheirOwnFactionWhileItIsOnThatSide()
    {
        // The west, the first faction on the good side, and the hillfolk are both good. The elder of the hillfolk is
        // corrupted to good, and still serves the hillfolk, until they fall back to neutral on the second day: then the
        // elder, still good, serves the west.
        var run = Run.Start(
            Load(
                Json(people: [new Person("elder", "hillfolk", "ashford"), new Person("raider", "east", "coldwell")], hillfolk: 80),
                SwayScenario.Anchor("breaking", SwayScenario.Corrupt("elder", "good"), day: 23),
                SwayScenario.Anchor("wavering", SwayScenario.Shift("hillfolk", -60), day: 24)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal((Core.Characters.CharacterState.Corrupted, TestSides.Good), (run.StateOf("elder"), run.SideOf("elder")));
        Assert.Equal("hillfolk", run.Snapshot().Characters.Single(c => c.Id == "elder").Faction);

        run.SimulateTick();
        Assert.Equal(TestSides.Good, run.SideOf("elder"));
        Assert.Equal("west", run.Snapshot().Characters.Single(c => c.Id == "elder").Faction);
    }

    [Theory]
    [InlineData(0, "hillfolk", -60, "elder")]
    [InlineData(80, "west", -160, "warden")]
    public void CompanionsNewlyOnOppositeSidesPartWaysTheNewlyOpposedOneLeavingAlone(int hillfolk, string faction, int by, string leaving)
    {
        var run = Run.Start(
            Load(
                Json(people: [new Person("warden", "west", "ashford", Company: "wayfarers"), new Person("elder", "hillfolk", "ashford", Company: "wayfarers")], hillfolk: hillfolk),
                SwayScenario.Anchor("turning", SwayScenario.Shift(faction, by), day: 24)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal([("wayfarers", "The wayfarers", new[] { "warden", "elder" })], run.Companies.Select(c => (c.Id, c.Name, c.Members.ToArray())));

        run.SimulateTick();
        string staying = leaving == "warden" ? "elder" : "warden";
        Assert.Equal(
            [("wayfarers", "The wayfarers", new[] { staying }), (leaving, $"The {leaving}", new[] { leaving })],
            run.Companies.Select(c => (c.Id, c.Name, c.Members.ToArray())));
        Assert.All(run.Companies, c => Assert.Equal(new Core.Maps.AtPlace("ashford"), c.Position));
    }

    [Fact]
    public void CompanionsPartWaysTheDayTheSwayPhaseChangesASide()
    {
        // The horde at Brookend harms a place the hillfolk care about on the first day, moving them from 55 away from the
        // evil side by the default harm shift of 5, to 60: the elder joins the good side, opposed to the raider.
        var run = Run.Start(
            Load(Json(
                armies: [ArmyScenario.Army("horde", "east", "brookend")],
                people: [new Person("raider", "east", "ashford", Company: "wayfarers"), new Person("elder", "hillfolk", "ashford", Company: "wayfarers")],
                hillfolk: 55,
                hillfolkCare: "brookend")),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(TestSides.Good, run.SideOfFaction("hillfolk"));
        Assert.Equal([("wayfarers", new[] { "raider" }), ("elder", new[] { "elder" })], run.Companies.Select(c => (c.Id, c.Members.ToArray())));
    }

    [Theory]
    [InlineData(0, +60)]
    [InlineData(80, -51)]
    public void ANeutralMayTravelWithEitherSide(int hillfolk, int by)
    {
        var run = Run.Start(
            Load(
                Json(people: [new Person("warden", "west", "ashford", Company: "wayfarers"), new Person("elder", "hillfolk", "ashford", Company: "wayfarers")], hillfolk: hillfolk),
                SwayScenario.Anchor("turning", SwayScenario.Shift("hillfolk", by), day: 23)),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal([("wayfarers", new[] { "warden", "elder" })], run.Companies.Select(c => (c.Id, c.Members.ToArray())));
    }

    [Theory]
    [InlineData("east", +71)]
    [InlineData("west", -160)]
    public void ACaptiveWhoseCaptorsAreNoLongerOfTheSideOpposedToThemWalksFreeTheNextDay(string faction, int by)
    {
        // The raider, with perception 10, holds the warden, with stealth 1, from the first day, so the warden seldom gets
        // away by an escape contest (0.011 a day). The same evening the captors' side or the captive's changes.
        var scenario = Load(
            Json(people: [new Person("warden", "west", "ashford", Stealth: 1), new Person("raider", "east", "coldwell", Prowess: 10)]),
            SwayScenario.Anchor("ambush", $$"""{ "kind": "changeState", "character": "warden", "state": "subdued", "byCompanyOf": "raider" }, {{SwayScenario.Shift(faction, by)}}""", day: 23));

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            Assert.Equal(CharacterState.Subdued, run.StateOf("warden"));

            run.SimulateTick();
            Assert.Equal(CharacterState.Active, run.StateOf("warden"));
            Assert.Equal(["24 September 3018: The warden gets away from The raider. [west, east]"], run.Chronicle.Entries.Where(e => e.Tick == 1).Select(Known));
            Assert.Equal(["raider", "warden"], run.Companies.Select(c => c.Id));
            Assert.All(run.Companies, c => Assert.Equal(new Core.Maps.AtPlace("coldwell"), c.Position));
        }
    }

    [Fact]
    public void ACaptiveHeldByAnArmyThatIsNoLongerOfTheSideOpposedToThemWalksFreeTheNextDay()
    {
        // The squire is always taken at Ashford, by the horde, which has no leader, and would get away from it by an escape
        // contest only 0.12 of the days. That evening the east falls back to neutral.
        var scenario = Load(
            Json(
                armies: [ArmyScenario.Army("guard", "west", "ashford", strength: 100), ArmyScenario.Army("horde", "east", "ashford", strength: 5000)],
                people: [new Person("squire", "west", "ashford", Prowess: 1, Stealth: 1)],
                battles: """{ "battleDanger": 10 }"""),
            SwayScenario.Anchor("parley", SwayScenario.Shift("east", +71), day: 23));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Start(scenario, seed);
            run.SimulateTick();
            Assert.Equal((CharacterState.Subdued, "horde"), (run.StateChanges.Single().To, run.StateChanges.Single().By));

            run.SimulateTick();
            Assert.Equal(CharacterState.Active, run.StateOf("squire"));
            Assert.Contains("24 September 3018: The squire gets away from The horde. [west, east]", run.Chronicle.Entries.Select(Known));
        }
    }

    private static string Restore(string character) =>
        $$"""{ "kind": "changeState", "character": "{{character}}", "state": "active" }""";
}
