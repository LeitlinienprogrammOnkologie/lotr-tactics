using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// Armies of opposite sides at the same place fight one round a day until one side has no army there (design §9, spec
/// "Battles"). Each round, each side's casualties come from the other side's strength scaled by morale, times the
/// scenario's casualty rate, with seeded noise. Losses reduce strength and cost morale in proportion to the share of
/// strength lost, and an army brought to zero strength is destroyed. The chronicle says when a battle begins and when
/// it ends, with its length in days and each side's losses, known to the factions with an army there.
/// </summary>
public class BattleTests
{
    [Fact]
    public void EachSideLosesTheOtherSidesStrengthScaledByMoraleTimesTheCasualtyRateUntilOneSideIsDestroyed()
    {
        // Without noise, at a casualty rate of 0.5 and 100 morale lost for the whole strength: in the first round the
        // raiders lose 1000 * 1.0 * 0.5 = 500 of 600, dropping to 100 strength and 100 - 100 * 500/600 = 16.67 morale,
        // and the guard lose 600 * 1.0 * 0.5 = 300, dropping to 700 and 70 morale. In the second the raiders would lose
        // 700 * 0.7 * 0.5 = 245, more than the 100 left, and the guard lose 100 * 0.1667 * 0.5 = 8.33, so 8, ending on
        // 692 and 70 - 100 * 8/700 = 68.86 morale.
        var run = Run.Start(
            Load(Json(
                armies: [Army("guard", "west", "ashford", strength: 1000, morale: 100), Army("raiders", "east", "ashford", strength: 600, morale: 100)],
                battles: BattleSection(casualtyRate: 0.5, noise: 0, moraleLoss: 100))),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(
            [("guard", 700, 70.0), ("raiders", 100, 16.67)],
            run.Armies.Select(a => (a.Id, a.Strength, Math.Round(a.Morale, 2))));

        run.SimulateTick();
        var guard = Assert.Single(run.Armies);
        Assert.Equal(("guard", 692, 68.86), (guard.Id, guard.Strength, Math.Round(guard.Morale, 2)));
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: battle is joined at Ashford. [west, east]",
                "24 September 3018: The raiders are destroyed at Ashford. [west, east]",
                "24 September 3018: the battle at Ashford ends after 2 days; the good side lost 308 and the evil side 600. [west, east]",
                "24 September 3018: The guard take Ashford for The West. [west]",
            ],
            KnownWithoutSightings(run));
    }

    [Theory]
    [InlineData("west", "west")]
    [InlineData("west", "hillfolk")]
    [InlineData("east", "hillfolk")]
    [InlineData("east", "east")]
    public void ArmiesOfTheSameSideOrWhereOneIsNeutralDoNotFight(string faction, string otherFaction)
    {
        var run = Run.Start(
            Load(Json(armies: [Army("first", faction, "ashford", strength: 1000), Army("second", otherFaction, "ashford", strength: 1000)])),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal([("first", 1000, 80.0), ("second", 1000, 80.0)], run.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        string side = faction == "west" ? "The West" : "The East";
        Assert.Equal(
            ["23 September 3018: the run starts.", $"23 September 3018: The first take Ashford for {side}."],
            run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void AMuchStrongerArmyDestroysAMuchWeakerOneAndBothLoseStrengthAndMorale()
    {
        // At the starting casualty rate of 0.1, the raiders lose about 300 of their 1000 in the first round and the guard
        // about 80 of 3000; the raiders' morale falls faster than their strength, so they are gone in four rounds or so.
        // With no break or rout threshold, no army breaks, and the battle is fought to the end.
        var scenario = Load(Json(
            armies: [Army("guard", "west", "ashford", strength: 3000, morale: 100), Army("raiders", "east", "ashford", strength: 1000, morale: 80)],
            battles: BattleSection()));

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(scenario, seed);

            var guard = Assert.Single(run.Armies);
            Assert.Equal("guard", guard.Id);
            Assert.InRange(guard.Strength, 2500, 2999);
            Assert.InRange(guard.Morale, 80, 99.9);
            Assert.Contains(run.Chronicle.Entries, e => e.Text.EndsWith("The raiders are destroyed at Ashford.", StringComparison.Ordinal));
            Assert.Contains(
                run.Chronicle.Entries,
                e => e.Text.Contains("the battle at Ashford ends after", StringComparison.Ordinal)
                    && e.Text.EndsWith($"the good side lost {3000 - guard.Strength} and the evil side 1000.", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void ABattleEndsWhenOneSidesArmiesHaveAllMarchedAway()
    {
        // The raiders march the one travel day from Coldwell to Brookend on the first day, fight the guard there at the
        // end of it, and march on for Ashford the next morning.
        var run = Run.Start(
            Load(Json(
                armies: [Army("guard", "west", "brookend", strength: 1000), Army("raiders", "east", "coldwell", strength: 1000, goes: "ashford")],
                battles: BattleSection(casualtyRate: 0.1, noise: 0))),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal([("guard", 920), ("raiders", 920)], run.Armies.Select(a => (a.Id, a.Strength)));
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: The raiders march from Coldwell for Brookend. [east]",
                "23 September 3018: The raiders arrive at Brookend. [east]",
                "23 September 3018: battle is joined at Brookend. [west, east]",
                "24 September 3018: The raiders march from Brookend for Ashford. [east]",
                "24 September 3018: the battle at Brookend ends after 1 days; the good side lost 80 and the evil side 80. [west, east]",
                "24 September 3018: The guard take Brookend for The West. [west]",
            ],
            KnownWithoutSightings(run));
    }

    [Fact]
    public void ArmiesPassingEachOtherOnARouteDoNotFight()
    {
        var run = Run.Start(
            Load(Json(armies: [
                Army("guard", "west", "brookend", strength: 1000, marchPace: 2, goes: "ashford"),
                Army("raiders", "east", "ashford", strength: 1000, marchPace: 2, goes: "brookend")])),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal([("guard", 1000, "ashford"), ("raiders", 1000, "brookend")], run.Armies.Select(a => (a.Id, a.Strength, Place(a))));
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Text.Contains("battle", StringComparison.Ordinal));
    }

    [Fact]
    public void ANeutralArmyAtTheBattleKnowsOfItUnharmedAndOneElsewhereDoesNot()
    {
        var there = Run.Complete(Load(Json(armies: [.. HostileArmies, Army("herders", "hillfolk", "ashford", strength: 500)])), seed: 1);
        var elsewhere = Run.Complete(Load(Json(armies: [.. HostileArmies, Army("herders", "hillfolk", "dunmere", strength: 500)])), seed: 1);

        Assert.Contains(("herders", 500, 80.0), there.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        Assert.Equal(3, Battle(there).Count);
        Assert.All(Battle(there), e => Assert.Equal(["west", "east", "hillfolk"], e.KnownTo));
        Assert.Equal(3, Battle(elsewhere).Count);
        Assert.All(Battle(elsewhere), e => Assert.Equal(["west", "east"], e.KnownTo));
    }

    private static string[] HostileArmies =>
        [Army("guard", "west", "ashford", strength: 3000, morale: 100), Army("raiders", "east", "ashford", strength: 300)];

    [Fact]
    public void TheSameSeedGivesTheSameBattleWhateverOtherArmiesTheScenarioFields()
    {
        // The noise on each army's losses is drawn for that army on that day, so an army elsewhere, listed first, takes
        // no draw from the battle.
        string[] battle = [Army("guard", "west", "ashford", strength: 1500), Army("raiders", "east", "ashford", strength: 1200)];
        var alone = Load(Json(armies: battle));
        var withAnother = Load(Json(armies: [Army("herders", "hillfolk", "dunmere"), .. battle]));

        for (ulong seed = 1; seed <= 5; seed++)
        {
            var first = Run.Complete(alone, seed);
            var again = Run.Complete(alone, seed);
            var beside = Run.Complete(withAnother, seed);

            Assert.Equal(Texts(first), Texts(again));
            Assert.Equal(Texts(first), Texts(beside));
            Assert.Equal(StrengthAndMorale(first), StrengthAndMorale(beside).Where(a => a.Id != "herders"));
        }

        Assert.NotEqual(StrengthAndMorale(Run.Complete(alone, 1)), StrengthAndMorale(Run.Complete(alone, 2)));
    }

    private static string? Place(Core.Armies.Army army) => (army.Position as Core.Maps.AtPlace)?.Place;

    private static List<Core.Chronicles.ChronicleEntry> Battle(Run run) =>
        [.. run.Chronicle.Entries.Where(e => e.Text.Contains("battle", StringComparison.Ordinal) || e.Text.Contains("destroyed", StringComparison.Ordinal))];

    private static List<(string Id, int Strength, double Morale)> StrengthAndMorale(Run run) =>
        [.. run.Armies.Select(a => (a.Id, a.Strength, a.Morale))];

    /// <summary>Every entry but the armies sighting each other, with the factions that know it.</summary>
    private static List<string> KnownWithoutSightings(Run run) =>
        [.. run.Chronicle.Entries
            .Where(e => !e.Text.Contains(" sight ", StringComparison.Ordinal))
            .Select(e => $"{e.Text} [{string.Join(", ", e.KnownTo)}]")];

    private static List<string> Texts(Run run) => [.. run.Chronicle.Entries.Select(e => e.Text)];
}
