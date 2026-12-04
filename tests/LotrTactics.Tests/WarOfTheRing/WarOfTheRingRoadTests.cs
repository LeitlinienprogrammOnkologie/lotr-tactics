using LotrTactics.Core.Calendars;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The Road's arc in the whole war (milestone 5's spec, P12 and "Verdicts and tuning"; ticket 29): Frodo reaches Rivendell
/// with the Ring in 60 to 75% of runs without Fate, as in milestone 1, and three points spent well move that by 10 to 20
/// percentage points for him and against him, on both seed ranges (design §3, §15, ADR-0010). How the arc was tuned to it,
/// and which plans of three points move it most, is in docs/war-of-the-ring-tuning.md.
/// </summary>
/// <remarks>
/// The outcome is the event itself: Frodo is at Rivendell, in a company there, and holds the Ring. The arc was tuned by
/// <c>the-nine-go-home</c> firing, which needs only that he is there while no one of the Shadow's side holds the Ring, so it
/// also fires when a companion carries it for him. That is not the same: over these seeds it fired on 7 to 20 of each
/// thousand runs where the event never came about, and always with the Ring in other hands (whole-branch review of
/// milestone 5). A run is played until he is there with the Ring, the war has its verdict, or the day the Company of the
/// Ring set out from Rivendell, 25 December 3018 (App. B). In these runs he came with it on 17 November 3018 at the latest.
/// </remarks>
public class WarOfTheRingRoadTests
{
    private static readonly CalendarDate CompanySetsOut = WarOfTheRing.Scenario.Calendar.Parse("25 December 3018");

    private static readonly FateReach FrodoReachesRivendell = new(
        WarOfTheRing.Scenario, WithTheRingAtRivendell, settled: run => WithTheRingAtRivendell(run) || run.Verdict is not null || run.Date >= CompanySetsOut);

    /// <summary>
    /// The plan that moved it furthest for Frodo of every way to spend three points on the four hinges that move it, when the
    /// arc was tuned: all three against the attack below Weathertop.
    /// </summary>
    private static readonly Lazy<IReadOnlyList<OutcomeShift>> ForFrodo = new(() => FrodoReachesRivendell.With(new Placement("weathertop", -3, Tick: 0)));

    /// <summary>The plan that moved it furthest against him, when the arc was tuned: all three against Gildor's Elves.</summary>
    private static readonly Lazy<IReadOnlyList<OutcomeShift>> AgainstFrodo = new(() => FrodoReachesRivendell.With(new Placement("gildors-elves", -3, Tick: 0)));

    [Fact]
    public void WithoutFateFrodoReachesRivendellWithTheRingInSixtyToSeventyFivePercentOfRuns()
    {
        Assert.All(ForFrodo.Value, s => Assert.InRange(s.Without, 0.60, 0.75));
    }

    [Fact]
    public void ThreePointsSpentWellForFrodoBringHimThereTenToTwentyPercentagePointsMoreOften()
    {
        Assert.All(ForFrodo.Value, s => Assert.InRange(s.Shift, 0.10, 0.20));
    }

    [Fact]
    public void ThreePointsSpentWellAgainstHimBringHimThereTenToTwentyPercentagePointsLessOften()
    {
        Assert.All(AgainstFrodo.Value, s => Assert.InRange(s.Shift, -0.20, -0.10));
    }

    private static bool WithTheRingAtRivendell(Run run) =>
        run.HolderOf("one-ring") == "frodo"
        && run.Companies.Any(company => company.Members.Contains("frodo") && company.Position is AtPlace { Place: "rivendell" });
}
