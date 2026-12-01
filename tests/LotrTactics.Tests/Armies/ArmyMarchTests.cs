using LotrTactics.Core.Armies;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Armies;

/// <summary>
/// An army marches along routes towards the place its goal names, one day of marching per tick, taking each route's
/// travel days times its march pace (design §5, spec "World model additions"). Its departures and arrivals are known
/// to its own faction. The scenarios are on <see cref="Scenarios.TestScenario.TravelMap"/>.
/// </summary>
public class ArmyMarchTests
{
    [Fact]
    public void AnArmyMarchesToThePlaceItsGoalNamesAndTheChronicleSaysWhenItSetsOutAndArrives()
    {
        var run = Run.Start(Load(Json(armies: [Army("raiders", "east", "ashford", goes: "brookend")])), seed: 1);

        run.SimulateTick();
        Assert.Equal(new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 1), Raiders(run).Position);

        run.SimulateTick();
        Assert.Equal(new AtPlace("brookend"), Raiders(run).Position);
        Assert.Equal(
            [
                "23 September 3018: the run starts. [west, east, hillfolk]",
                "23 September 3018: The raiders march from Ashford for Brookend. [east]",
                "24 September 3018: The raiders arrive at Brookend. [east]",
                "24 September 3018: The raiders take Brookend for The East. [east]",
            ],
            run.Chronicle.Entries.Select(e => $"{e.Text} [{string.Join(", ", e.KnownTo)}]"));
    }

    [Fact]
    public void AnArmyWithAQuickMarchPaceCoversSeveralRoutesInADay()
    {
        // Ashford to Brookend is 1.5 travel days and Brookend to Coldwell 1, so at a march pace of 0.5 the whole way takes
        // 1.25 days.
        var run = Run.Start(Load(Json(armies: [Army("raiders", "east", "ashford", marchPace: 0.5m, goes: "coldwell")])), seed: 1);

        run.SimulateTick();
        Assert.Equal(new OnRoute("brookend-coldwell", From: "brookend", To: "coldwell", DaysTravelled: 0.25m), Raiders(run).Position);

        run.SimulateTick();
        Assert.Equal(new AtPlace("coldwell"), Raiders(run).Position);
        Assert.Equal(
            [
                "23 September 3018: the run starts.",
                "23 September 3018: The raiders march from Ashford for Brookend.",
                "23 September 3018: The raiders arrive at Brookend.",
                "23 September 3018: The raiders march from Brookend for Coldwell.",
                "24 September 3018: The raiders arrive at Coldwell.",
                "24 September 3018: The raiders take Coldwell for The East.",
            ],
            run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void AnArmyWithASlowMarchPaceTakesLongerOverARoute()
    {
        // At a march pace of 2, the 1.5 travel days from Ashford to Brookend take three days.
        var run = Run.Start(Load(Json(armies: [Army("raiders", "east", "ashford", marchPace: 2, goes: "brookend")])), seed: 1);

        run.SimulateTicks(2);
        Assert.Equal(new OnRoute("ashford-brookend", From: "ashford", To: "brookend", DaysTravelled: 2), Raiders(run).Position);

        run.SimulateTick();
        Assert.Equal(new AtPlace("brookend"), Raiders(run).Position);
        Assert.Equal("25 September 3018: The raiders arrive at Brookend.", run.Chronicle.Entries[^2].Text);
    }

    [Fact]
    public void AnArmyWithoutGoalsStaysWhereItIs()
    {
        var run = Run.Start(Load(Json(armies: [Army("raiders", "east", "ashford")])), seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(new AtPlace("ashford"), Raiders(run).Position);
        Assert.Equal(
            ["23 September 3018: the run starts.", "23 September 3018: The raiders take Ashford for The East."],
            run.Chronicle.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ArmiesMarchInTheOrderTheScenarioListsThem()
    {
        var run = Run.Start(
            Load(Json(armies: [
                Army("raiders", "east", "coldwell", goes: "brookend"),
                Army("riders", "east", "ashford", marchPace: 0.5m, goes: "brookend")])),
            seed: 1);

        run.SimulateTick();

        Assert.Equal(
            [
                "23 September 3018: The raiders march from Coldwell for Brookend.",
                "23 September 3018: The raiders arrive at Brookend.",
                "23 September 3018: The riders march from Ashford for Brookend.",
                "23 September 3018: The riders arrive at Brookend.",
            ],
            run.Chronicle.Entries.Skip(1).Take(4).Select(e => e.Text));
    }

    private static Army Raiders(Run run) => run.Armies.Single(a => a.Id == "raiders");
}
