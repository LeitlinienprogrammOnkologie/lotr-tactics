using LotrTactics.Core.Anchors;
using LotrTactics.Core.Maps;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// At dawn on 4 March 3019, while Isengard's army still lies about the Hornburg, Gandalf comes back with Erkenbrand and a
/// thousand men of the Westfold on foot, and the army, caught between them and the walls, loses heart.
/// </summary>
public class DawnAtTheHornburgTests
{
    private const string Seeks = "gandalf-seeks-erkenbrand";

    private const string AnchorId = "dawn-at-the-hornburg";

    // The Huorns are kept from swallowing Isengard's army, which would take it from the run the same day.
    private static readonly (string, bool)[] GandalfRidesOff = [("second-battle-of-the-fords", true), (Seeks, true), ("huorns-swallow-the-host", false)];

    [Fact]
    public void TheDawnFollowsGandalfsRideAndComesOn4MarchWhileTheHornburgIsBesieged()
    {
        var anchor = Assert.Single(HelmsDeep.Scenario.Anchors, a => a.Id == AnchorId);
        Assert.Contains(new AnchorFired(Seeks), anchor.Preconditions);
        Assert.Contains(new BattleAt("hornburg"), anchor.Preconditions);

        int rolled = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.PlayUntilRolled(AnchorId, seed, GandalfRidesOff);
            if (run.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            rolled++;
            Assert.Equal("4 March 3019", HelmsDeep.DateOf(roll.Tick));
        }

        Assert.InRange(rolled, 15, 20);
    }

    [Fact]
    public void WhereItFiresGandalfAndErkenbrandComeToTheHornburgWithAThousandMenAndTheHostLosesHeart()
    {
        int came = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var helped = HelmsDeep.PlayUntilRolled(AnchorId, seed, [.. GandalfRidesOff, (AnchorId, true)]);
            var alone = HelmsDeep.PlayUntilRolled(AnchorId, seed, [.. GandalfRidesOff, (AnchorId, false)]);
            if (helped.AnchorRolls.SingleOrDefault(r => r.Anchor == AnchorId) is not { } roll)
            {
                continue;
            }

            came++;
            var footmen = Assert.Single(helped.Armies, a => a.Id == "westfold-footmen");
            Assert.Equal((HelmsDeep.Rohan, 1000, new AtPlace("hornburg") as Position), (footmen.Faction, footmen.Strength, footmen.Position));
            if (footmen.Leader is not null)
            {
                Assert.Equal("gandalf", footmen.Leader);
                var gandalfs = Assert.Single(helped.Companies, c => c.Has("gandalf"));
                Assert.Equal(new AtPlace("hornburg"), gandalfs.Position);
                Assert.True(gandalfs.Has("erkenbrand") || helped.StateOf("erkenbrand") != Core.Characters.CharacterState.Active);
            }

            foreach (string army in new[] { "uruk-hai", "dunlendings" })
            {
                Assert.Equal(
                    Assert.Single(alone.Armies, a => a.Id == army).Morale - 20,
                    Assert.Single(helped.Armies, a => a.Id == army).Morale,
                    precision: 9);
            }

            var entry = Assert.Single(helped.Chronicle.Entries, e => e.Tick == roll.Tick && e.Text.Contains("Gandalf", StringComparison.Ordinal) && e.Text.Contains("dawn", StringComparison.Ordinal));
            Assert.Equal([HelmsDeep.Rohan, HelmsDeep.FreePeoples, HelmsDeep.Isengard], entry.KnownTo);
        }

        Assert.InRange(came, 15, 20);
    }

    [Fact]
    public void IfGandalfNeverRodeOffNoHelpComesAtDawn()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var run = HelmsDeep.Play(seed, (Seeks, false), (AnchorId, true));

            Assert.DoesNotContain(run.AnchorRolls, r => r.Anchor == AnchorId);
            Assert.DoesNotContain(run.Armies, a => a.Id == "westfold-footmen");
        }
    }

    [Fact]
    public void FatePlacementsOnTheDawnMoveHowOftenTheHornburgFalls()
    {
        // User stories 4 and 5: Fate decides whether help comes, and so how often the Hornburg falls. Help is already
        // likely (95%), so making it certain spares the Hornburg only in a few runs more; keeping it away dooms it.
        double Fell(params (string Anchor, bool Fires)[] settled) =>
            Enumerable.Range(1, 200).Count(seed => HelmsDeep.Play((ulong)seed, settled).EndedBy == "hornburg-falls") / 200.0;

        double asItStands = Fell();
        double withHelp = Fell((AnchorId, true));
        double withoutHelp = Fell((AnchorId, false));

        Assert.True(withHelp < asItStands - 0.01, $"With help raised, the Hornburg fell in {withHelp:P0} of runs, against {asItStands:P0}.");
        Assert.True(withoutHelp > asItStands + 0.3, $"With help lowered, the Hornburg fell in {withoutHelp:P0} of runs, against {asItStands:P0}.");
    }
}
