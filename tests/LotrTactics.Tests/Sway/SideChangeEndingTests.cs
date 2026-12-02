using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Sway.SideChangeScenario;
using Person = LotrTactics.Tests.Armies.LeaderScenario.Person;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// The ending rule counts the sides as they are now (spec "What a change of side does"; design §10, ADR-0003): a side
/// that gains its first character during a run can fall from then on, a swayed faction can revive a fallen side's last
/// stand, and a side whose characters' faction falls back to neutral can fall. The scenarios are
/// <see cref="SideChangeScenario"/>s, whose last stands last <see cref="LastStandDays"/> days.
/// </summary>
public class SideChangeEndingTests
{
    private static readonly Person[] People =
    [
        new("warden", "west", "ashford"),
        new("raider", "east", "coldwell"),
        new("elder", "hillfolk", "dunmere"),
    ];

    [Fact]
    public void ASideThatGainsItsFirstCharacterDuringARunCanFallFromThenOn()
    {
        // No one starts on the evil side until the elder's hillfolk join it on the first day. The elder is killed on the
        // second, so the evil side's last stand opens then, and closes two days later.
        var run = Run.Complete(
            Load(
                Json(people: [People[0], People[2]]),
                SwayScenario.Anchor("rousing", SwayScenario.Shift("hillfolk", -60), day: 23),
                SwayScenario.Anchor("fall", Kill("elder", by: "warden"), day: 24)),
            seed: 1);

        Assert.Equal(("good-wins", 1 + LastStandDays), (run.EndedBy, run.Tick));
    }

    [Fact]
    public void AFactionSwayedToAFallenSideRevivesItsLastStand()
    {
        // The raider, the evil side's only character, is killed on the first day, opening its last stand. On the second,
        // the elder's hillfolk join the evil side, and the run goes on to the deadline.
        var run = Run.Start(
            Load(
                Json(people: People),
                SwayScenario.Anchor("fall", Kill("raider", by: "warden"), day: 23),
                SwayScenario.Anchor("rousing", SwayScenario.Shift("hillfolk", -60), day: 24)),
            seed: 1);

        run.SimulateTick();
        Assert.Equal(0, run.LastStandOf(TestSides.Evil));

        run.SimulateTick();
        Assert.Null(run.LastStandOf(TestSides.Evil));

        while (!run.IsOver)
        {
            run.SimulateTick();
        }

        Assert.Equal("deadline", run.EndedBy);
    }

    [Fact]
    public void ASideWhoseOnlyCharactersFactionFallsBackToNeutralFalls()
    {
        var run = Run.Complete(
            Load(Json(people: [People[0], People[1]]), SwayScenario.Anchor("swaying", SwayScenario.Shift("west", -71), day: 23)),
            seed: 1);

        Assert.Equal(("evil-wins", LastStandDays), (run.EndedBy, run.Tick));
    }

    private static string Kill(string character, string by) =>
        $$"""{ "kind": "changeState", "character": "{{character}}", "state": "killed", "byCompanyOf": "{{by}}" }""";
}
