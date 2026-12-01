using LotrTactics.Core.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// Defending a fortified place is worth something (design §9, spec "Battles"): the place's garrison, the armies of its
/// owner's side, have their casualties each round divided by 1 plus the scenario's fortifications factor times the
/// place's fortifications. So a battle at a fortified place lasts longer, and the chronicle calls it a siege. A siege is
/// not a mechanism of its own: it is a battle at a place with fortifications above zero.
/// </summary>
public class SiegeTests
{
    [Theory]
    [InlineData("west", 850, 85.0, 100, 16.67)]
    [InlineData("east", 700, 70.0, 350, 58.33)]
    public void TheGarrisonLosesItsShareDividedByOnePlusTheFortificationsFactorTimesTheFortifications(
        string owner, int guardStrength, double guardMorale, int raidersStrength, double raidersMorale)
    {
        // Without noise, at a casualty rate of 0.5 and a fortifications factor of 0.5, Brookend's fortifications of 2
        // divide the garrison's losses by 1 + 0.5 * 2 = 2. Held by the west, the guard lose 600 * 0.5 / 2 = 150 of 1000
        // (15 morale) and the raiders 1000 * 0.5 = 500 of 600; held by the east, the guard lose 300 and the raiders
        // 500 / 2 = 250 (100 * 250/600 = 41.67 morale).
        var run = Run.Start(
            Load(Json(
                armies: [Army("guard", "west", "brookend", strength: 1000, morale: 100), Army("raiders", "east", "brookend", strength: 600, morale: 100)],
                places: [Place("brookend", owner: owner, fortifications: 2)],
                battles: Rules(casualtyRate: 0.5, fortificationsFactor: 0.5))),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [("guard", guardStrength, guardMorale), ("raiders", raidersStrength, raidersMorale)],
            run.Armies.Select(a => (a.Id, a.Strength, Math.Round(a.Morale, 2))));
    }

    [Fact]
    public void TheSameArmiesHoldOutLongerAtAFortifiedPlaceThanAtAnOpenOne()
    {
        // The guard are outnumbered and lose in the open and behind Brookend's fortifications of 1 alike, but there their
        // losses are divided by 1 + 0.5 * 1 = 1.5, so the battle lasts about five days rather than three.
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var open = Run.Complete(Load(Outnumbered(fortifications: 0)), seed);
            var fortified = Run.Complete(Load(Outnumbered(fortifications: 1)), seed);

            Assert.Equal("raiders", Assert.Single(open.Armies).Id);
            Assert.Equal("raiders", Assert.Single(fortified.Armies).Id);
            Assert.True(DaysOfBattle(fortified) > DaysOfBattle(open), $"Seed {seed}: {DaysOfBattle(fortified)} days fortified, {DaysOfBattle(open)} in the open.");
        }
    }

    [Fact]
    public void AStrongEnoughFortressLetsASmallerArmyBeatALargerOne()
    {
        // Behind fortifications of 8 the guard's losses are divided by 1 + 0.5 * 8 = 5: on the first day they lose about
        // 120 of 1000 to the raiders' 400 of 1500, and the raiders' morale goes first. They are gone in about five days.
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = Run.Complete(Load(Outnumbered(fortifications: 8)), seed);

            Assert.Equal("guard", Assert.Single(run.Armies).Id);
            Assert.Contains(run.Chronicle.Entries, e => e.Text.EndsWith("The raiders are destroyed at Brookend.", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData(1, "west", "23 September 3018: the siege of Brookend begins. [west, east]")]
    [InlineData(1, null, "23 September 3018: the siege of Brookend begins. [west, east]")]
    [InlineData(0, "west", "23 September 3018: battle is joined at Brookend. [west, east]")]
    public void ABattleThatBeginsAtAFortifiedPlaceIsTheSiegeOfIt(int fortifications, string? owner, string begins)
    {
        var run = Run.Start(
            Load(Json(
                armies: [Army("guard", "west", "brookend"), Army("raiders", "east", "brookend")],
                places: [Place("brookend", owner: owner, fortifications: fortifications)])),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            ["23 September 3018: the run starts. [west, east, hillfolk]", begins],
            run.Chronicle.Entries
                .Where(e => !e.Text.Contains(" sight ", StringComparison.Ordinal))
                .Select(e => $"{e.Text} [{string.Join(", ", e.KnownTo)}]"));
    }

    [Fact]
    public void AnOpenPlaceProtectsNoOneWhoeverOwnsIt()
    {
        // With fortifications of 0, owning the place changes nothing: the battle goes as it does on unowned ground.
        string[] armies = [Army("guard", "west", "brookend", strength: 1500), Army("raiders", "east", "brookend", strength: 1200)];
        var unowned = Load(Json(armies: armies, battles: Rules(noise: 0.2, fortificationsFactor: 3)));
        var owned = Load(Json(armies: armies, places: [Place("brookend", owner: "west")], battles: Rules(noise: 0.2, fortificationsFactor: 3)));

        for (ulong seed = 1; seed <= 5; seed++)
        {
            var first = Run.Complete(unowned, seed);
            var second = Run.Complete(owned, seed);

            Assert.Equal(first.Chronicle.Entries.Select(e => e.Text), second.Chronicle.Entries.Select(e => e.Text));
            Assert.Equal(first.Armies.Select(a => (a.Id, a.Strength, a.Morale)), second.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        }
    }

    /// <summary>The guard, 1000 strong, holding Brookend with <paramref name="fortifications"/> against 1500 raiders.</summary>
    private static string Outnumbered(int fortifications) =>
        Json(
            armies: [Army("guard", "west", "brookend", strength: 1000, morale: 100), Army("raiders", "east", "brookend", strength: 1500, morale: 100)],
            places: [Place("brookend", owner: "west", fortifications: fortifications)],
            battles: Rules(casualtyRate: 0.4, noise: 0.2));

    /// <summary>The length of the run's one battle in days, from its battle-ends entry.</summary>
    private static int DaysOfBattle(Run run)
    {
        var ends = Assert.Single(run.Chronicle.Entries, e => e.Text.Contains("ends after", StringComparison.Ordinal));
        return int.Parse(
            System.Text.RegularExpressions.Regex.Match(ends.Text, @"ends after (\d+) days").Groups[1].Value,
            System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A "battles" section with no noise, unless given, and the fortifications factor. Its break and rout thresholds are
    /// 0, so no army breaks and every battle is fought until one side is destroyed.
    /// </summary>
    private static string Rules(double casualtyRate = 0.1, double fortificationsFactor = 0.5, double noise = 0) =>
        string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{{ \"casualtyRate\": {casualtyRate}, \"noise\": {noise}, \"fortificationsFactor\": {fortificationsFactor}, \"breakThreshold\": 0, \"routThreshold\": 0 }}");
}
