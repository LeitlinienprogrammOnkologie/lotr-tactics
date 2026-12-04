using LotrTactics.Core.Runs;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.Snapshots;

/// <summary>
/// What a snapshot says of when an anchor can roll, so that Fate's panel can list near ones first (design §11): the tick the
/// scenario's dates let it roll from, while that is still to come, and whether it can't roll any more. The scenario starts on
/// 23 September 3018 (tick 0), and September has 30 days.
/// </summary>
public class AnchorDaysSnapshotTests
{
    [Fact]
    public void AnAnchorsSnapshotSaysFromWhichTickItsDateWindowsLetItRollUntilTheyDo()
    {
        var run = Start(
            Anchor("free", 1, NotFired("late")),
            Anchor("now", 1, Window(from: "23 September 3018")),
            Anchor("soon", 1, Window(from: "25 September 3018")),
            Anchor("late", 1, Window(from: "2 October 3018"), Window(from: "28 September 3018")));

        Assert.Equal([null, null, 2, 9], OpensOf(run));
        run.SimulateTicks(2);
        Assert.Equal([null, null, null, 9], OpensOf(run));
        run.SimulateTicks(8);
        Assert.Equal([null, null, null, null], OpensOf(run));
    }

    [Fact]
    public void AnAnchorOpensNoSoonerThanOneItNeedsToHaveFiredWhateverItsOwnDates()
    {
        var run = Start(
            Anchor("echo", 1, Fired("answer"), Window(from: "24 September 3018")),
            Anchor("answer", 1, Fired("call")),
            Anchor("call", 1, Window(from: "30 September 3018")),
            Anchor("later", 1, Fired("call"), Window(from: "3 October 3018")));

        Assert.Equal([7, 7, 7, 10], OpensOf(run));
        run.SimulateTicks(8);
        Assert.Equal([null, null, null, 10], OpensOf(run));
    }

    /// <summary>The miss and the call roll on tick 1, the first at 0% and the second at 100%. The day's end is still within a window that closes on it.</summary>
    [Fact]
    public void AnAnchorHasPassedOnceItsDatesOrWhatTheOthersDidKeepItFromEverRolling()
    {
        var run = Start(
            Anchor("miss", 0, Window(from: "24 September 3018")),
            Anchor("call", 1, Window(from: "24 September 3018")),
            Anchor("closing", 1, Fired("never"), Window(to: "25 September 3018")),
            Anchor("after-the-miss", 1, Fired("miss")),
            Anchor("and-after-that", 1, Fired("after-the-miss")),
            Anchor("without-the-call", 1, NotFired("call"), Fired("never")),
            Anchor("without-the-miss", 1, NotFired("miss"), Fired("never")),
            Anchor("never", 1, Window(from: "20 October 3018")));

        Assert.Equal([], PassedOf(run));
        run.SimulateTicks(2);
        Assert.Equal(["after-the-miss", "and-after-that", "without-the-call"], PassedOf(run));
        run.SimulateTicks(1);
        Assert.Equal(["closing", "after-the-miss", "and-after-that", "without-the-call"], PassedOf(run));
    }

    [Fact]
    public void AnchorsThatNeedEachOtherToHaveFiredFirstNeverRoll()
    {
        var run = Start(Anchor("hen", 1, Fired("egg")), Anchor("egg", 1, Fired("hen")), Anchor("cook", 1, Fired("egg")));

        Assert.Equal(["hen", "egg", "cook"], PassedOf(run));
    }

    [Fact]
    public void AnAnchorThatRolledHasNoTimeToCome()
    {
        var run = Start(Anchor("call", 1, Window(from: "23 September 3018", to: "23 September 3018")));

        run.SimulateTicks(5);

        Assert.Equal((0, null, false), run.Snapshot().Anchors.Select(a => (a.RolledOn, a.Opens, a.Passed)).Single());
    }

    private static Run Start(params string[] anchors) =>
        Run.Start(TestScenario.Load(TestScenario.Json("23 September 3018", "30 October 3018"), map: null, anchors), seed: 1);

    private static IEnumerable<int?> OpensOf(Run run) => run.Snapshot().Anchors.Select(a => a.Opens);

    private static IEnumerable<string> PassedOf(Run run) => run.Snapshot().Anchors.Where(a => a.Passed).Select(a => a.Id);

    private static string Fired(string anchor) => $$"""{ "kind": "fired", "anchor": "{{anchor}}" }""";

    private static string NotFired(string anchor) => $$"""{ "kind": "notFired", "anchor": "{{anchor}}" }""";

    private static string Window(string? from = null, string? to = null) =>
        "{ \"kind\": \"dateWindow\""
        + (from is null ? "" : $", \"from\": \"{from}\"")
        + (to is null ? "" : $", \"to\": \"{to}\"")
        + " }";

    private static string Anchor(string id, double probability, params string[] preconditions) =>
        $$"""
        { "id": "{{id}}", "name": "{{id}}", "probability": {{probability}}, "template": "{date}: {{id}} fires.",
          "preconditions": [ {{string.Join(", ", preconditions)}} ] }
        """;
}
