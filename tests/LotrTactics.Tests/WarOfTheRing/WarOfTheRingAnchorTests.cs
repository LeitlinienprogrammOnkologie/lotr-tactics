using System.Text.RegularExpressions;
using LotrTactics.Core.Anchors;
using LotrTactics.Core.Batches;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The War of the Ring's anchors are those the user reviewed in docs/war-of-the-ring/anchors.md (milestone 5, tickets 23
/// and 27; spec, "Anchors"), read from its tables, so the data and the review name the same anchors with the same values.
/// </summary>
public partial class WarOfTheRingAnchorTests
{
    private static readonly Scenario Scenario = WarOfTheRing.Scenario;

    /// <summary>
    /// The anchors are the review's, in its order: its arcs in the order of the document, each anchor in the order of its
    /// arc's tables, since a miss stands right after its hinge (anchors, "27, the order"), with its name, chance, source,
    /// whether it's a hinge and what it follows. The ten alike in "The Ring taken" are written out, each named for its
    /// bearer as the cast names them.
    /// </summary>
    [Fact]
    public void TheAnchorsAreTheReviewedOnesByArcInTheirOrder()
    {
        Assert.Equal(
            AnchorsList.Anchors.Select(a => ((string?)a.Arc, a.Id, NameOf(a), a.Probability, a.Hinge, a.Follows, (string?)a.Source)),
            Scenario.Anchors.Select(a => (a.Arc, a.Id, a.Name, (decimal)a.Probability, a.Hinge, a.Follows, a.Source)));
        Assert.Equal(
            (43, 4, 10),
            (Scenario.Anchors.Count, Scenario.Anchors.Select(a => a.Arc).Distinct().Count(), Scenario.Anchors.Count(a => a.Hinge)));
    }

    /// <summary>
    /// What each anchor needs and does is what the review says (anchors, "What each needs and does"): every id the review
    /// names in what it needs is in its preconditions, and every one it names in what it does in its effects, with every
    /// amount, such as a hope of +10, a loss of 900 men or a weight of 100. The dates it needs are its date windows, each
    /// "from" or "by" the day the review gives, and no others.
    /// </summary>
    [Fact]
    public void WhatEachAnchorNeedsAndDoesIsWhatTheReviewSays()
    {
        Assert.All(AnchorsList.Anchors, listed =>
        {
            var anchor = Scenario.Anchors.Single(a => a.Id == listed.Id);
            var needs = anchor.Preconditions.SelectMany(Named).ToHashSet(StringComparer.Ordinal);
            var does = anchor.Effects.SelectMany(Named).ToHashSet(StringComparer.Ordinal);
            var amounts = anchor.Effects.SelectMany(AmountsOf).ToHashSet();

            Assert.All(AnchorsList.IdsIn(listed.Needs), id => Assert.True(needs.Contains(id), $"{listed.Id} needs nothing of '{id}'."));
            Assert.All(AnchorsList.IdsIn(listed.Does), id => Assert.True(
                does.Contains(id) || KeepsFromRolling(listed.Id, id), $"{listed.Id} does nothing to '{id}'."));
            Assert.All(AnchorsList.NumbersIn(listed.Does), n => Assert.True(amounts.Contains(n), $"{listed.Id} has no amount of {n}."));
            Assert.Equal(
                DateNeeded().Matches(listed.Needs).Select(m => $"{m.Groups["bound"].Value.ToLowerInvariant()} {m.Groups["date"].Value}").Order(StringComparer.Ordinal),
                anchor.Preconditions.OfType<DateWindow>().SelectMany(WindowOf).Order(StringComparer.Ordinal));
        });
    }

    /// <summary>
    /// A batch of the war says how often each of its anchors rolls and fires, in the scenario's order (spec, "Verdicts and
    /// tuning"). Five of Rohan's and all six of the Ents' never roll, as the review expected (anchors, "Which can roll
    /// now"): no anchor before the arc of the Breaking brings Gandalf and the three hunters to Fangorn or Edoras, nor Merry
    /// and Pippin to Treebeard, and Éomer stays at Aldburg, away from Gríma.
    /// </summary>
    [Fact]
    public void ABatchSaysHowOftenEachAnchorRollsAndThoseThatWaitForTheBreakingNeverDo()
    {
        var report = Batch.Complete(Scenario, new SeedRange(1, 100));

        Assert.Equal(Scenario.Anchors.Select(a => a.Id), report.Anchors.Select(a => a.Anchor));
        Assert.Equal(
            [
                "three-hunters-meet-gandalf", "eomer-arrested", "gandalf-heals-theoden", "gandalf-seeks-erkenbrand", "dawn-at-the-hornburg",
                "felling-at-the-eaves", "entmoot-turns-away", "ents-march", "ents-break-isengard", "huorns-gather", "huorns-swallow-the-host",
            ],
            report.Anchors.Where(a => a.Rolled == 0 && !a.Anchor.StartsWith("the-ring-comes-to-barad-dur-black-rider-", StringComparison.Ordinal)).Select(a => a.Anchor));
        Assert.All(report.Anchors.Where(a => a.Rolled > 0), a => Assert.InRange(a.Fired, 0, a.Rolled));
    }

    /// <summary>
    /// The name of a listed anchor: the document's, or for one of the ten alike, its bearer's name as the cast has it, with a
    /// small "the", in place of the first one's.
    /// </summary>
    private static string NameOf(ListedAnchor anchor) =>
        anchor.Bearer is not { } bearer ? anchor.Name : anchor.Name.Replace("the Witch-king", Small(Scenario.Character(bearer).Name), StringComparison.Ordinal);

    private static string Small(string name) => name.StartsWith("The ", StringComparison.Ordinal) ? "the" + name[3..] : name;

    /// <summary>
    /// Whether <paramref name="other"/> is an anchor that needs <paramref name="anchor"/> not to have fired, as the decoy
    /// beds keep the raid on the inn from rolling: that's what one does to the other.
    /// </summary>
    private static bool KeepsFromRolling(string anchor, string other) =>
        Scenario.Anchors.SingleOrDefault(a => a.Id == other) is { } follower
        && follower.Preconditions.OfType<AnchorNotFired>().Any(n => n.Anchor == anchor);

    /// <summary>A window's days as the review writes them, such as "from 11 October" and "by 27 September".</summary>
    private static IEnumerable<string> WindowOf(DateWindow window)
    {
        if (window.From is { } from)
        {
            yield return $"from {DayOf(from)}";
        }

        if (window.To is { } to)
        {
            yield return $"by {DayOf(to)}";
        }
    }

    /// <summary>The day and month of <paramref name="date"/>, such as "11 October": the review leaves out the year.</summary>
    private static string DayOf(CalendarDate date) => string.Join(' ', Scenario.Calendar.Format(date).Split(' ')[..2]);

    /// <summary>The ids an anchor's precondition names: characters, places, anchors, armies, factions, sides and items.</summary>
    private static IEnumerable<string> Named(AnchorPrecondition precondition) =>
        precondition switch
        {
            CharactersAtPlace at => [.. at.Characters, at.Place],
            AnchorFired fired => [fired.Anchor],
            AnchorNotFired notFired => [notFired.Anchor],
            BattleAt battle => [battle.Place],
            PlaceOwned owned => [owned.Owner.Place, .. new[] { owned.Owner.Faction, owned.Owner.Side?.Id }.OfType<string>()],
            FactionOnSide onSide => [onSide.Faction, onSide.Side.Id],
            SidesHostile hostile => [hostile.First.Id, hostile.Second.Id],
            ArmyAt army => [army.Army, army.Place],
            ItemDestroyed destroyed => [destroyed.Item],
            ItemHeldBy held => [held.Item, held.Character],
            ItemHeldOnSide held => [held.Item, held.Side.Id],
            _ => [],
        };

    /// <summary>The ids an anchor's effect names, those of the goals it gives among them.</summary>
    private static IEnumerable<string> Named(AnchorEffect effect) =>
        effect switch
        {
            MoveCharacter move => [move.Character, move.Place],
            JoinCompany join => [join.Character, join.CompanyOf],
            LeaveCompany leave => [leave.Character],
            ChangeState change => new[] { change.Character, change.ByCompanyOf, change.Side?.Id }.OfType<string>(),
            TransferItem transfer => new[] { transfer.Item, transfer.To, transfer.From }.OfType<string>(),
            DestroyItem destroy => new[] { destroy.Item, destroy.Holder }.OfType<string>(),
            AdjustPool adjust => new[] { adjust.Character, adjust.CorruptsTo?.Id }.OfType<string>(),
            RewriteGoals rewrite => [rewrite.Character, .. rewrite.Goals.SelectMany(Named)],
            PlantPositionBelief plant => [plant.Faction, .. plant.Characters, .. new[] { plant.Place }.OfType<string>()],
            PlantHolderBelief plant => new[] { plant.Faction, plant.Item, plant.Holder }.OfType<string>(),
            ShiftDisposition shift => [shift.Faction, shift.Side.Id],
            SetHostility set => [set.First.Id, set.Second.Id],
            RewriteArmyGoals rewrite => [rewrite.Army, .. rewrite.Goals.SelectMany(Named)],
            ArmyEffect army => [army.Army],
            _ => [],
        };

    private static IEnumerable<string> Named(Goal goal) =>
        goal switch
        {
            PlaceGoal place => [place.Place],
            HuntGoal hunt => [hunt.Character],
            HuntItemGoal hunt => [hunt.Item],
            SwayFactionGoal sway => [sway.Faction],
            _ => [],
        };

    /// <summary>The amounts an anchor's effect has, without their signs: pools, armies' strength and morale, shifts and weights.</summary>
    private static IEnumerable<decimal> AmountsOf(AnchorEffect effect) =>
        effect switch
        {
            AdjustPool adjust => [Math.Abs((decimal)adjust.By)],
            AdjustArmy adjust => [Math.Abs(adjust.StrengthBy), Math.Abs((decimal)adjust.MoraleBy)],
            ShiftDisposition shift => [Math.Abs(shift.By)],
            RewriteGoals rewrite => rewrite.Goals.Select(g => (decimal)g.Weight),
            RewriteArmyGoals rewrite => rewrite.Goals.Select(g => (decimal)g.Weight),
            _ => [],
        };

    /// <summary>A day an anchor needs, as the review writes it: "from 11 October", "From 22 February" or "by 27 September".</summary>
    [GeneratedRegex(@"\b(?<bound>[Ff]rom|by) (?<date>[0-9]+ [A-Z][a-z]+)")]
    private static partial Regex DateNeeded();
}
