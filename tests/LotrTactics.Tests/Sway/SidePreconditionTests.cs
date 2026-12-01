using LotrTactics.Core.Anchors;
using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using static LotrTactics.Tests.Sway.SwayScenario;

namespace LotrTactics.Tests.Sway;

/// <summary>
/// Anchors can depend on a faction's side (spec "Anchors"): good, evil or neutral, as it stands when the anchor is
/// considered. At the end of the day, an anchor later in the list sees a change of side an earlier one brought about. The
/// scenarios are <see cref="SwayScenario"/>s, with the woodfolk starting neutral at +40.
/// </summary>
public class SidePreconditionTests
{
    [Fact]
    public void AnAnchorOnAFactionsSideRollsOnceTheFactionIsOnThatSide()
    {
        var run = Run.Start(
            Load(
                Json(woodfolk: 40),
                Anchor("early", "", preconditions: OnSide(Woodfolk, "good")),
                Anchor("rousing", Shift(Woodfolk, +20), day: 24),
                Anchor("march", "", preconditions: OnSide(Woodfolk, "good")),
                Anchor("sleep", "", preconditions: OnSide(Woodfolk, "neutral")),
                Anchor("dark", "", preconditions: OnSide(Woodfolk, "evil"))),
            seed: 1);

        run.SimulateTicks(4);

        Assert.Equal(
            [
                new AnchorRoll("sleep", 0, 1, Fired: true),
                new AnchorRoll("rousing", 1, 1, Fired: true),
                new AnchorRoll("march", 1, 1, Fired: true),
                new AnchorRoll("early", 2, 1, Fired: true),
            ],
            run.AnchorRolls);
    }
}
