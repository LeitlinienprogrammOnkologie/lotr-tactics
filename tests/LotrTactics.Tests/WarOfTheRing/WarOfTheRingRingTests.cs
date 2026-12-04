using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// The One Ring, Fate's price and the war's two verdicts (milestone 5, ticket 27; spec, "Items", "Verdicts and tuning"):
/// the Ring as the review proposed it in docs/war-of-the-ring/anchors.md, "The Ring", and the war decided by its fate.
/// </summary>
public class WarOfTheRingRingTests
{
    private static readonly Scenario Scenario = WarOfTheRing.Scenario;

    private static readonly Item Ring = Scenario.Item("one-ring");

    private static readonly string[] TheNine = ["witch-king", .. Enumerable.Range(1, 8).Select(n => $"black-rider-{n}")];

    /// <summary>
    /// The Ring has the values the review proposed: its drain, its claim, what wearing it does and its lure, and that it can
    /// be destroyed only at Sammath Naur, that Sauron made it, that he and the Nine are bound to it and Mordor's armies lose
    /// heart with it, and what it brings when it's back with him. Frodo has it on the first day, and it corrupts to the
    /// Shadow's side.
    /// </summary>
    [Fact]
    public void TheRingHasTheValuesTheReviewProposed()
    {
        var ring = AnchorsList.Ring;
        Assert.Equal(
            ("the One Ring", "frodo", "shadow"),
            (Ring.Name, Ring.Holder, Ring.CorruptsTo?.Id));
        Assert.Equal(AnchorsList.NumbersIn(ring["Drain"]), [(decimal)Single<Drain>().PerDay]);
        Assert.Equal(AnchorsList.NumbersIn(ring["Claim"]), [(decimal)Single<Claim>().WillAtMost]);
        var worn = Single<Worn>();
        Assert.Equal(AnchorsList.NumbersIn(ring["Worn"]), [(decimal)worn.StealthBonus, (decimal)worn.ExtraDrain, (decimal)worn.SignalledBonus]);
        Assert.Equal("mordor", worn.SignalTo);
        var lure = Single<Lure>();
        Assert.Equal(AnchorsList.NumbersIn(ring["Lure"]), [(decimal)lure.Strength]);
        Assert.Equal(1m, lure.Range);
        Assert.Equal(AnchorsList.IdsIn(ring["Destroyed"]), [Single<RestrictedDestruction>().Place]);
        Assert.Equal(Assert.Single(AnchorsList.IdsIn(ring["Maker"])), Ring.Maker);

        var bound = Single<Bound>();
        Assert.Equal([.. AnchorsList.IdsIn(ring["Bound"]), .. TheNine], bound.Characters);
        Assert.Equal(["mordor"], bound.Factions);
        Assert.Equal(AnchorsList.NumbersIn(ring["Bound"]), [(decimal)bound.MoraleLoss]);

        var back = Single<ReturnedToMaker>();
        Assert.Equal(AnchorsList.NumbersIn(ring["Back with its maker"]), [(decimal)back.MoraleBy, (decimal)back.HopeDrainPerDay]);
        Assert.Equal(0, back.StrengthBy);
        Assert.Single(Scenario.Items);
    }

    /// <summary>Mordor starts out believing that Frodo holds the Ring, as in the Road (cast, "Factions").</summary>
    [Fact]
    public void MordorStartsOutBelievingThatFrodoHoldsTheRing()
    {
        Assert.Equal([new ItemHolding("one-ring", "frodo")], Scenario.Faction("mordor").BelievedHolders);
        Assert.All(Scenario.Factions.Where(f => f.Id != "mordor"), f => Assert.Empty(f.BelievedHolders));
    }

    /// <summary>
    /// Fate has 12 points priced by the odds (design §3 and §16, ADR-0010): a point doubles or halves a hinge's odds, at
    /// most four stand on one, points that stood 30 days count one and a half times, and a withdrawal returns half of
    /// those placed on an earlier day (ticket 31).
    /// </summary>
    [Fact]
    public void FateHasTwelvePointsPricedByTheOdds()
    {
        Assert.Equal(12m, Scenario.Fate.Budget);
        Assert.Equal(new OddsPrice(PerPoint: 2, Limit: 4, EarlyDays: 30, EarlyFactor: 1.5, WithdrawalReturns: 0.5m), Scenario.Fate.Price);
    }

    /// <summary>
    /// The Ring destroyed decides the war for the Free Peoples (spec, "Verdicts and tuning"). No anchor destroys it yet, so
    /// one brings Frodo to Sammath Naur on the first day and destroys it there. Sauron and the Nine, bound to it, die with
    /// it, and Mordor's armies lose 60 morale each, down to 0.
    /// </summary>
    [Fact]
    public void TheRingDestroyedDecidesTheWarForTheFreePeoples()
    {
        var run = Run.Start(WarOfTheRing.WithAnchorsFirst(Unmade(bringFrodo: true)), seed: 1);
        run.SimulateTick();

        Assert.True(run.IsDestroyed("one-ring"));
        Assert.Equal(("the-ring-destroyed", "free-peoples", 0), (run.Verdict?.Id, run.Verdict?.Side.Id, run.Verdict?.Tick));
        Assert.Contains(run.Chronicle.Entries, e => e.Text.Contains("The One Ring is unmade in the fire", StringComparison.Ordinal));
        Assert.All(["sauron", .. TheNine], c => Assert.Equal((c, CharacterState.Killed), (c, run.StateOf(c))));
        Assert.Equal(
            Scenario.Armies.Where(a => a.Faction == "mordor").Select(a => (a.Id, Math.Max(0, a.Morale - 60))),
            run.Armies.Where(a => a.Faction == "mordor").Select(a => (a.Id, a.Morale)));
        Assert.All(run.Armies.Where(a => a.Faction != "mordor"), a => Assert.Equal(Scenario.Armies.Single(s => s.Id == a.Id).Morale, a.Morale));
    }

    /// <summary>
    /// The Ring can be destroyed only at Sammath Naur (anchors, "The Ring"): the same anchor that leaves Frodo in Hobbiton
    /// comes to nothing, and no verdict comes of it.
    /// </summary>
    [Fact]
    public void TheRingCanBeDestroyedOnlyAtSammathNaur()
    {
        var run = Run.Start(WarOfTheRing.WithAnchorsFirst(Unmade(bringFrodo: false)), seed: 1);
        run.SimulateTick();

        Assert.False(run.IsDestroyed("one-ring"));
        Assert.Equal("frodo", run.HolderOf("one-ring"));
        Assert.Null(run.Verdict);
        Assert.Contains(run.Chronicle.Entries, e => e.Text.Contains("but the One Ring can play no part in it", StringComparison.Ordinal));
    }

    /// <summary>
    /// The Ring back with Sauron decides the war for his side (spec, "Verdicts and tuning"). An anchor gives it to the
    /// Witch-king at Barad-dûr on the first day, and the war's own anchor for him passes it to Sauron the same evening
    /// (anchors, "Arc: The Ring taken"). Mordor's armies gain 10 morale, up to 100, and from the next day everyone on the
    /// Free Peoples' side loses a point of hope a day.
    /// </summary>
    [Fact]
    public void TheRingHeldBySauronDecidesTheWarForTheShadow()
    {
        var run = Run.Start(WarOfTheRing.WithAnchorsFirst(TakenToBaradDur), seed: 1);
        run.SimulateTick();

        Assert.Equal("sauron", run.HolderOf("one-ring"));
        Assert.Contains(run.AnchorRolls, r => r is { Anchor: "the-ring-comes-to-barad-dur-witch-king", Tick: 0, Fired: true });
        Assert.Equal(("the-ring-back-with-sauron", "shadow", 0), (run.Verdict?.Id, run.Verdict?.Side.Id, run.Verdict?.Tick));
        Assert.Equal(
            Scenario.Armies.Where(a => a.Faction == "mordor").Select(a => (a.Id, Math.Min(100, a.Morale + 10))),
            run.Armies.Where(a => a.Faction == "mordor").Select(a => (a.Id, a.Morale)));

        double elrond = run.PoolsOf("elrond").Hope;
        for (int day = 0; day < 10; day++)
        {
            run.SimulateTick();
        }

        Assert.Equal(elrond - 10, run.PoolsOf("elrond").Hope);
        Assert.Equal(100, run.PoolsOf("sauron").Hope);
        Assert.Equal(("the-ring-back-with-sauron", 0), (run.Verdict?.Id, run.Verdict?.Tick));
    }

    /// <summary>An anchor that destroys the Ring on the first evening, having brought Frodo to Sammath Naur, or not.</summary>
    private static string Unmade(bool bringFrodo) =>
        $$"""
        { "id": "the-ring-unmade", "name": "The Ring is unmade", "probability": 1, "source": "A test",
          "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
          "effects": [
            {{(bringFrodo ? """{ "kind": "moveCharacter", "character": "frodo", "place": "sammath-naur" },""" : "")}}
            { "kind": "destroyItem", "item": "one-ring", "byForce": true } ],
          "template": "{date}: The Ring is unmade." }
        """;

    /// <summary>An anchor that gives the Ring to the Witch-king and brings him to Barad-dûr on the first evening.</summary>
    private const string TakenToBaradDur =
        """
        { "id": "the-ring-taken", "name": "The Ring is taken", "probability": 1, "source": "A test",
          "preconditions": [ { "kind": "dateWindow", "from": "23 September 3018" } ],
          "effects": [
            { "kind": "transferItem", "item": "one-ring", "to": "witch-king", "byForce": true },
            { "kind": "moveCharacter", "character": "witch-king", "place": "barad-dur" } ],
          "template": "{date}: The Ring is taken." }
        """;

    private static T Single<T>() where T : ItemEffect => Assert.Single(Ring.Effects.OfType<T>());
}
