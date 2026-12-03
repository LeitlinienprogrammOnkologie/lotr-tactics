using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Armies.ArmyScenario;

namespace LotrTactics.Tests.Battles;

/// <summary>
/// An edge place (design §5, spec P6) stands for a land beyond the theatre: an ordinary place, except that no army can
/// capture it. Here Brookend is one. <see cref="CaptureTests"/> shows the same armies taking it as an ordinary place.
/// </summary>
public class EdgePlaceTests
{
    [Theory]
    [InlineData("west")]
    [InlineData(null)]
    public void NoArmyTakesAnEdgePlaceWhetherAnotherSideOwnsItOrNoOneDoes(string? owner)
    {
        var run = Run.Start(
            LoadWithEdge(Json(armies: [Army("raiders", "east", "brookend")], places: [Place("brookend", owner)])),
            seed: 1);

        run.SimulateTicks(3);

        Assert.Equal(new AtPlace("brookend"), run.Armies.Single().Position);
        Assert.Equal(owner, run.OwnerOf("brookend"));
        Assert.Empty(run.Captures);
    }

    [Fact]
    public void ArmiesAndCompaniesStandAtAnEdgePlaceAndMarchFromIt()
    {
        // Both set out from Brookend for Coldwell, a day's travel away, which is an ordinary place.
        var run = Run.Start(
            LoadWithEdge(Json(
                armies: [Army("raiders", "east", "brookend", goes: "coldwell")],
                places: [Place("brookend", "west"), Place("coldwell", "west")],
                scouts: new Scouts("east", "brookend", Goes: "coldwell"))),
            seed: 1);
        Assert.Equal(new AtPlace("brookend"), run.Armies.Single().Position);
        Assert.Equal(new AtPlace("brookend"), run.Companies.Single().Position);

        run.SimulateTick();

        Assert.Equal(new AtPlace("coldwell"), run.Armies.Single().Position);
        Assert.Equal(new AtPlace("coldwell"), run.Companies.Single().Position);
        Assert.Equal([new Capture("coldwell", "west", "east", "raiders", 0)], run.Captures);
    }

    [Fact]
    public void ArmiesFightAtAnEdgePlaceAndTheWinnerTakesNothing()
    {
        // As in CaptureTests, the guard (1000) destroy the raiders (300) in the first round, and stand at Brookend alone.
        var run = Run.Start(
            LoadWithEdge(Json(
                armies:
                [
                    Army("guard", "west", "brookend", strength: 1000, morale: 100),
                    Army("raiders", "east", "brookend", strength: 300, morale: 100),
                ],
                battles: BattleSection(casualtyRate: 0.5, noise: 0))),
            seed: 1);

        run.SimulateTicks(2);

        Assert.Equal(["guard"], run.Armies.Select(a => a.Id));
        Assert.Contains(run.Chronicle.Entries, e => e.Text == "23 September 3018: The raiders are destroyed at Brookend.");
        Assert.Null(run.OwnerOf("brookend"));
        Assert.Empty(run.Captures);
    }
}
