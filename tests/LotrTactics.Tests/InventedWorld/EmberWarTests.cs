using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Verdicts;
using LotrTactics.Tests.Items;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;
using static LotrTactics.Tests.InventedWorld.EmberWar;

namespace LotrTactics.Tests.InventedWorld;

/// <summary>
/// The invented world's war, played (spec "Invented test world"): each case shows a rule of a war among many sides in a
/// world written for none of them. Unless a case says otherwise, it is the golden run's seed.
/// </summary>
public class EmberWarTests
{
    [Fact]
    public void TheCrownTheMarchesAndTheHordeFightOneBattleAtScorchgateAndEachSideLosesMenInTheSameRound()
    {
        // The Sorrin spears and the Vell guard both come against the Ashen Host at Scorchgate. The allies don't strike
        // each other, but each strikes the horde and the horde splits its strike between them, so all three lose men.
        var run = Run.Start(Scenario, seed: 1);
        bool foughtByThree = false;
        while (!run.IsOver && !foughtByThree)
        {
            var before = ArmiesAt(run, "scorchgate");
            run.SimulateTick();
            var after = ArmiesAt(run, "scorchgate");
            foughtByThree =
                before.Select(a => a.Side).Distinct().Count() == 3
                && before.All(b => after.Any(a => a.Army == b.Army && a.Strength < b.Strength));
        }

        Assert.True(foughtByThree);
        Assert.Equal([Marches, Crown, Ashen], ArmiesAt(run, "scorchgate").Select(a => a.Side));
        while (!run.Chronicle.Entries.Any(e => e.Kind == "battleEnds"))
        {
            run.SimulateTick();
        }

        var end = run.Chronicle.Entries.First(e => e.Kind == "battleEnds");
        Assert.Matches(@"^\d+ Sowing 412: The fighting at Scorchgate is over after \d+ day\(s\)\. The Crown has lost [1-9]\d*, the Marches [1-9]\d* and the horde [1-9]\d*\.$", end.Text);
    }

    [Fact]
    public void ScorchgateFallsToTheMarchesArmyThoughTheCrownsFoughtForItBesideThem()
    {
        // When the Ashen Host gives way, the Vell guard and the Sorrin spears both stand at Scorchgate. The pass goes to
        // the first of them in the scenario's order, the Margrave's spears, and the Crown's army takes nothing.
        var run = PlayUntil(r => r.Captures.Any(c => c.Place == "scorchgate"));

        Assert.Equal(new Capture("scorchgate", Cinderhorde, Sorrin, "sorrin-spears", run.Tick - 1), run.Captures.Single(c => c.Place == "scorchgate"));
        Assert.Equal(Sorrin, run.OwnerOf("scorchgate"));
        Assert.Equal([("sorrin-spears", Marches), ("vell-guard", Crown)], ArmiesAt(run, "scorchgate").Select(a => (a.Army, a.Side)));
    }

    [Fact]
    public void TheHordeHarmingQuillmeresReedsSwaysItAwayFromTheHordeAndTowardBothSidesHostileToIt()
    {
        // Quillmere starts neutral, at +20 toward the Crown and +10 toward the Marches. On the first day the cinder
        // raiders stand in the Reedmarsh it cares about: 5 away from the horde, so 5 toward the Crown and 5 toward the
        // Marches, the two sides hostile to the horde. Tamsin Reed, the Crown's envoy, wins her contest with the elder:
        // 10 toward the Crown and so 10 away from the horde, while the Marches, the Crown's allies, are left alone.
        var run = PlayDays(1);

        Assert.Equal((35, 15, -15), Leaning(run, Quillmere));
        Assert.Equal(Side.Neutral, run.SideOfFaction(Quillmere));
    }

    [Fact]
    public void OnceTheMarchesAreHostileToTheCrownWhatMovesQuillmereTowardTheCrownMovesItAwayFromTheMarches()
    {
        // The day before the bargain, the raiders' harm still raised Quillmere toward the Marches. On the day of the
        // bargain it no longer does, since the Marches are at peace with the horde, and Tamsin Reed's won contest (10)
        // and the elder's pull toward the Crown (2) both lower it toward the Marches, now hostile to the Crown.
        var dayBefore = PlayDays(BargainTick());
        var dayOf = PlayDays(BargainTick() + 1);

        Assert.Empty(dayBefore.HostilityChanges);
        Assert.Equal((100, 60, -100), Leaning(dayBefore, Quillmere));
        Assert.Equal((100, 48, -100), Leaning(dayOf, Quillmere));
    }

    [Fact]
    public void TheLampwrightsWillRunsOutAndTheCinderLampTurnsHimToTheHordeItNames()
    {
        // Pell is factionless and neutral. The Cinder Lamp drains 5 of his 30 will a day and names the Ashen Horde as the
        // side it corrupts to, so once his will is spent he is in play for the horde, though neutral has no other side.
        var run = PlayUntil(r => r.StateOf("pell") == CharacterState.Corrupted);

        Assert.Equal(Ashen, run.SideOf("pell"));
        Assert.Equal(0, run.PoolsOf("pell").Will);
        Assert.Equal(new StateChange(run.Tick - 1, "pell", CharacterState.Active, CharacterState.Corrupted), run.StateChanges.Single(c => c.Character == "pell"));
        Assert.Equal(Side.Neutral, Run.Start(Scenario, 1).SideOf("pell"));
    }

    [Fact]
    public void WhenTheMarchesFallOutWithTheCrownTheEmbassyPartsAndTheCaptiveMargraveWalksFreeOfTheHordeTheNextDay()
    {
        // The Margrave's bargain makes the Marches hostile to the Crown and ends their hostility with the horde. The
        // embassy to Quillmere keeps Tamsin Reed, who comes first in it, and Edda Marl of the Marches leaves it alone.
        // The Margrave, held by the Kindler's war band since the first day, is no longer held by an enemy and goes free.
        var run = PlayUntil(r => r.HostilityChanges.Count > 0);
        int bargain = run.Tick - 1;

        Assert.Equal(
            [new HostilityChange(bargain, Crown, Marches, Hostile: true), new HostilityChange(bargain, Marches, Ashen, Hostile: false)],
            run.HostilityChanges);
        Assert.Equal(["tamsin"], run.Companies.Single(c => c.Id == "embassy").Members);
        Assert.Equal(["edda"], run.Companies.Single(c => c.Members.Contains("edda")).Members);
        Assert.Equal(CharacterState.Subdued, run.StateOf("aldric"));

        run.SimulateTick();

        Assert.Equal(CharacterState.Active, run.StateOf("aldric"));
        Assert.Equal(new StateChange(bargain + 1, "aldric", CharacterState.Subdued, CharacterState.Active, "vosks-company"), run.StateChanges.Last(c => c.Character == "aldric"));
    }

    [Fact]
    public void WithoutThePeaceInTheBargainTheMargraveIsStillHeldTheNextDay()
    {
        // The control: the same war, where the bargain only sets the Marches against the Crown. The Kindler's war band is
        // still the Margrave's enemy, and his stealth (1) against its perception (7) keeps him held.
        var scenario = With(json => json.Replace(
            """{ "kind": "setHostility", "sides": ["marches", "ashen"], "hostile": false },""", "", StringComparison.Ordinal));
        var run = PlayUntil(r => r.HostilityChanges.Count > 0, scenario: scenario);

        run.SimulateTick();

        Assert.Equal([new HostilityChange(run.Tick - 2, Crown, Marches, Hostile: true)], run.HostilityChanges);
        Assert.Equal(CharacterState.Subdued, run.StateOf("aldric"));
    }

    [Fact]
    public void EddaMarlsHopeRunsOutAndSheGivesUpWhereSheStandsTheDayTheMargraveYields()
    {
        // Her hope of 75 falls by 45 the day her lord turns on the Queen, and by 30 the day he yields. The anchor changes
        // only the Margrave's state, and he leaves for good. She gives up because her hope is spent, so she could be restored.
        var dayOfTheBargain = PlayDays(BargainTick() + 1);
        var run = PlayUntil(r => r.StateOf("edda") == CharacterState.GaveUp);

        Assert.Equal((CharacterState.Active, 30), (dayOfTheBargain.StateOf("edda"), dayOfTheBargain.PoolsOf("edda").Hope));
        Assert.Equal(0, run.PoolsOf("edda").Hope);
        Assert.Equal(
            [
                new StateChange(run.Tick - 1, "aldric", CharacterState.Active, CharacterState.GaveUp, Permanent: true),
                new StateChange(run.Tick - 1, "edda", CharacterState.Active, CharacterState.GaveUp),
            ],
            run.StateChanges.TakeLast(2));
        Assert.Equal(["edda"], run.Companies.Single(c => c.Members.Contains("edda")).Members);
    }

    [Fact]
    public void WithSomeHopeLeftEddaMarlStaysInTheWarAndTheMarchesDoNotFall()
    {
        // The control: the same war, where the Margrave's yielding costs her 10 less.
        var scenario = With(json => ItemScenario.Replace(json, "\"pool\": \"hope\", \"by\": -30", "\"pool\": \"hope\", \"by\": -20"));
        var run = PlayUntil(r => r.Tick > 18, scenario: scenario);

        Assert.Equal((CharacterState.Active, 10), (run.StateOf("edda"), run.PoolsOf("edda").Hope));
        Assert.Equal((CharacterState.GaveUp, false), (run.StateOf("aldric"), run.IsOver));
        Assert.Null(run.LastStandOf("marches"));
    }

    [Fact]
    public void TheCrownIsTheLastSideStandingAndWins()
    {
        // The Margrave leaves the war and Edda Marl gives up, so the Marches fall once their last stand of two days
        // closes, while the horde still stands and the war goes on. Then the Kindler is slain and the lampwright held, the
        // horde falls in its turn, and the Crown, the one side left, wins.
        var run = Play();

        Assert.Equal("crown-wins", run.EndedBy);
        int? marchesFell = run.LastStandOf("marches") + Scenario.EndingRule.LastStandDays;
        int? hordeFell = run.LastStandOf("ashen") + Scenario.EndingRule.LastStandDays;
        Assert.True(marchesFell < hordeFell);
        Assert.Equal(hordeFell, run.Chronicle.Entries[^1].Tick);
        Assert.Null(run.LastStandOf("crown"));
        Assert.Equal("19 Sowing 412: No one is left to stand against the Crown, and the Queen's lighthouse burns over a quiet country.", run.Chronicle.Entries[^1].Text);
    }

    [Fact]
    public void TheCinderLampIsSunkInTheLakeAtQuillmereWhereAloneItCanBeDestroyedAndTheEldersTakeHeart()
    {
        // The elders take the lamp from Pell at Quillmere, the one place it can be destroyed, and sink it. The anchor on
        // its having been destroyed, next in the list, sees that the same evening, and Elder Wenna's hope rises from 70.
        var run = PlayUntil(r => r.IsDestroyed("cinder-lamp"));

        Assert.Equal([new ItemDestruction(13, "cinder-lamp", "wenna")], run.ItemDestructions);
        Assert.Equal((13, true), run.AnchorRolls.Where(r => r.Anchor == "the-lamp-goes-out").Select(r => (r.Tick, r.Fired)).Single());
        Assert.Equal(90, run.PoolsOf("wenna").Hope);
    }

    [Fact]
    public void WereTheCinderwasteTheOnePlaceToDestroyTheLampItWouldOutlastTheWar()
    {
        // The control: the same war with a lamp only the Cinderwaste's fires can destroy. The elders seize Pell and take the
        // lamp as before, but they can't destroy it at Quillmere, and the anchor on its destruction never rolls.
        var run = Run.Complete(WithALampOnlyTheCinderwasteCanDestroy(), seed: 1);

        Assert.Equal((13, "quillmere-rises", "cinder-lamp"), run.SkippedEffects.Select(s => (s.Tick, s.Anchor, s.Subject)).Single());
        Assert.Contains(
            "14 Sowing 412: Quillmere seizes the lampwright, but the Cinder Lamp can play no part in it.", run.Chronicle.Entries.Select(e => e.Text));
        Assert.Equal((false, "wenna"), (run.IsDestroyed("cinder-lamp"), run.HolderOf("cinder-lamp")));
        Assert.DoesNotContain("the-lamp-goes-out", run.AnchorRolls.Select(r => r.Anchor));
    }

    [Fact]
    public void QuillmereSeizesTheLampwrightOnlyBecauseTheLampIsHeldForTheHorde()
    {
        // The control: a lamp that hardly drains him leaves Pell neutral, so it is held on no side but that of the neutral,
        // and the fisherfolk leave him alone on the day they would have seized him.
        var scenario = With(json => json.Replace("\"perDay\": 5", "\"perDay\": 0.1", StringComparison.Ordinal));
        var run = PlayUntil(r => r.Tick == 14, scenario: scenario);

        Assert.Equal((Vellmark, Crown), (run.OwnerOf("scorchgate"), run.SideOfFaction(Quillmere)));
        Assert.Equal((Side.Neutral, "pell"), (run.SideOf("pell"), run.HolderOf("cinder-lamp")));
        Assert.DoesNotContain("quillmere-rises", run.AnchorRolls.Select(r => r.Anchor));
        Assert.Contains("quillmere-rises", PlayDays(14).AnchorRolls.Select(r => r.Anchor));
    }

    [Fact]
    public void PellWhoTendedTheLampDiesAsItIsSunkAndTheHordeLosesHeart()
    {
        // The lamp's data binds Pell the lampwright and the Cinderhorde to it. The elders have just seized him, and no one
        // kills him but the lamp's going out. The control is the same war without the bond.
        var run = PlayUntil(r => r.IsDestroyed("cinder-lamp"));
        var unbound = PlayUntil(
            r => r.IsDestroyed("cinder-lamp"),
            scenario: With(json => ItemScenario.Replace(
                json, """{ "kind": "bound", "characters": ["pell"], "factions": ["cinderhorde"], "moraleLoss": 5 },""", "")));

        Assert.Equal(new StateChange(13, "pell", CharacterState.Subdued, CharacterState.Killed, Permanent: true), run.StateChanges.Last(c => c.Character == "pell"));
        Assert.Equal(CharacterState.Subdued, unbound.StateOf("pell"));
        Assert.Equal(
            unbound.Armies.Select(a => (a.Id, a.Faction == Cinderhorde ? a.Morale - 5 : a.Morale)),
            run.Armies.Select(a => (a.Id, a.Morale)));
        Assert.Equal(
            [
                "14 Sowing 412: The fire goes out of Pell the lampwright with the Cinder Lamp, and leaves no life in him.",
                "14 Sowing 412: the Ashen Host feel the cold where the Cinder Lamp burned, and lose heart.",
                "14 Sowing 412: the cinder raiders feel the cold where the Cinder Lamp burned, and lose heart.",
            ],
            run.Chronicle.Entries.Where(e => e.Kind is "boundKilled" or "boundMoraleLost").Select(e => e.Text));
    }

    [Fact]
    public void WereTheKindlerBoundToTheLampHeWouldFallWithItFarAwayAndNotToCaptainDorrin()
    {
        // The same war, where Vosk, who made the lamp, is bound to it too. He is in the Cinderwaste when it is sunk at
        // Quillmere, and the anchor on his fall never rolls.
        var run = Run.Complete(
            With(json => ItemScenario.Replace(json, "\"characters\": [\"pell\"]", "\"characters\": [\"pell\", \"vosk\"]")), seed: 1);

        Assert.Equal([(13, "vosk"), (13, "pell")], run.StateChanges.Where(c => c.To == CharacterState.Killed).Select(c => (c.Tick, c.Character)));
        Assert.DoesNotContain("the-kindler-falls", run.AnchorRolls.Select(r => r.Anchor));
        Assert.Equal("crown-wins", run.EndedBy);
    }

    [Fact]
    public void WereTheLampBroughtBackToTheKindlerWhoMadeItHisArmiesWouldGrowAndTheCrownsHopeFallDayByDay()
    {
        // The same war, where the fisherfolk are too late and the Kindler's riders carry the lamp off to him in the
        // Cinderwaste. Each of the horde's two armies gains 250 men and 10 morale that evening, and from the next day on
        // everyone on the Crown's side loses 3 hope a day. The Marches made peace with the horde in the bargain, so Margrave
        // Aldric and Edda Marl, hostile to it until then, lose none.
        var scenario = With(json => ItemScenario.Replace(
            ItemScenario.Replace(json, "and sink the Cinder Lamp in the deepest water.", "but the Kindler's riders are away with the Cinder Lamp."),
            """{ "kind": "destroyItem", "item": "cinder-lamp" }""",
            """{ "kind": "transferItem", "item": "cinder-lamp", "to": "vosk", "byForce": true }"""));
        var run = PlayUntil(r => r.Tick == 13, scenario: scenario);
        var before = run.Armies.ToList();

        run.SimulateTick();

        Assert.Equal([new ItemReturn(13, "cinder-lamp", "vosk")], run.ItemReturns);
        Assert.Equal(
            before.Select(a => a.Faction == Cinderhorde ? (a.Id, a.Strength + 250, a.Morale + 10) : (a.Id, a.Strength, a.Morale)),
            run.Armies.Select(a => (a.Id, a.Strength, a.Morale)));
        Assert.Contains(
            "14 Sowing 412: Vosk the Kindler has the Cinder Lamp again, and it burns as on the day it was made.", run.Chronicle.Entries.Select(e => e.Text));

        string[] people = ["isaveth", "dorrin", "tamsin", "wenna", "aldric", "edda", "vosk", "pell"];
        var hopes = people.Select(p => run.PoolsOf(p).Hope).ToList();
        run.SimulateTicks(2);

        Assert.Equal("vosk", run.HolderOf("cinder-lamp"));
        Assert.Equal([6, 6, 6, 6, 0, 0, 0, 0], people.Select((p, i) => hopes[i] - run.PoolsOf(p).Hope));
    }

    [Fact]
    public void TheWarIsDecidedForTheCrownTheDayItsArmyTakesTheCinderwasteWithTheLampSunkAndTheAftermathPlaysOut()
    {
        // The lamp was sunk the day before. The Vell guard take the Cinderwaste after that day's anchors have rolled, and the
        // verdict sees it that evening. The Ashen Host come back, are broken, and the Kindler falls, all in the aftermath.
        var run = PlayUntil(r => r.Verdict is not null);

        Assert.Equal(new Verdict("horde-broken", Crown, Tick: 14), run.Verdict);
        Assert.Equal((13, 14), (run.ItemDestructions.Single().Tick, run.Captures.Single(c => c.Place == "cinderwaste").Tick));
        var entry = run.Chronicle.Entries.Single(e => e.Kind == "verdict");
        Assert.StartsWith("15 Sowing 412: ", entry.Text, StringComparison.Ordinal);
        Assert.Equal([Vellmark, Sorrin, Cinderhorde, Quillmere], entry.KnownTo);
        Assert.Equal((CharacterState.Active, false), (run.StateOf("vosk"), run.IsOver));

        while (!run.IsOver)
        {
            run.SimulateTick();
        }

        Assert.Equal(("crown-wins", 18), (run.EndedBy, run.Tick));
        Assert.Equal(CharacterState.Killed, run.StateOf("vosk"));
        Assert.Equal(new Verdict("horde-broken", Crown, Tick: 14), run.Verdict);
    }

    [Fact]
    public void RaidersTakingVellhavenDecideTheWarForTheHordeAndWhatTheCrownWinsAfterwardsDoesNotChangeIt()
    {
        // The same war, where the cinder raiders come over the sea and take the Queen's own town on the fourth day. All that
        // decides the war for the Crown in the golden run comes about later, as it does there.
        var run = Run.Complete(WithRaidersAtTheIsles("""{ "kind": "capturePlace", "place": "vellhaven", "weight": 1 }"""), seed: 1);

        Assert.Equal(new Verdict("lighthouse-dark", Ashen, Tick: 3), run.Verdict);
        Assert.Equal((true, Vellmark, "crown-wins"), (run.IsDestroyed("cinder-lamp"), run.OwnerOf("cinderwaste"), run.EndedBy));
        Assert.Single(run.Chronicle.Entries, e => e.Kind == "verdict");
    }

    [Fact]
    public void WhereNoVerdictConditionHoldsTheWarIsDecidedForTheLastSideStandingOnTheDayItEnds()
    {
        // The same war with a lamp only the Cinderwaste's fires can destroy: the Crown never has both the lamp sunk and the
        // Cinderwaste, so it wins only as the last side standing, and the ending's entry is all there is to tell of it.
        var run = Run.Complete(WithALampOnlyTheCinderwasteCanDestroy(), seed: 1);

        Assert.Equal(("crown-wins", new Verdict("crown-wins", Crown, run.Tick)), (run.EndedBy, run.Verdict));
        Assert.DoesNotContain(run.Chronicle.Entries, e => e.Kind == "verdict");
    }

    [Fact]
    public void EachCharacterNamesTheirMainFactionAndPellTheLampwrightNone()
    {
        // Their factions list no members. Tamsin Reed and Edda Marl travel in one company and name one faction each.
        Assert.Equal(
            [(Vellmark, "isaveth dorrin tamsin"), (Sorrin, "aldric edda"), (Cinderhorde, "vosk"), (Quillmere, "wenna")],
            Scenario.Factions.Select(f => (f.Id, string.Join(' ', f.Members))));
        Assert.Equal([Vellmark, Sorrin], Scenario.Companies.Single(c => c.Id == "embassy").Members.Select(Scenario.FactionOf));
        Assert.Null(Scenario.FactionOf("pell"));
    }

    [Fact]
    public void TheVellCountryIsGroupedIntoRegionsAndTheSalternIslesOverTheSeaAreItsOneEdgePlace()
    {
        var map = Scenario.Map;

        Assert.Equal(
            [
                ("the Vell coast", "vellhaven brannock-ford"),
                ("the Sorrin uplands", "sorrin-keep"),
                ("the lake country", "quillmere reedmarsh"),
                ("the burnt lands", "scorchgate cinderwaste"),
                ("the outer sea", "saltern-isles"),
            ],
            map.Regions.Select(r => (r.Name, string.Join(' ', map.Places.Where(p => p.Region == r.Id).Select(p => p.Id)))));
        Assert.Equal(["saltern-isles"], map.Places.Where(p => p.Edge).Select(p => p.Id));
    }

    [Fact]
    public void RaidersHoldingTheSalternIslesNeverOwnThemThoughNoOneDoes()
    {
        // The same war, where the cinder raiders are at the isles from the first day instead of the Reedmarsh. They would
        // own an ordinary place that no one owns at the end of that day.
        var run = PlayUntil(r => r.Tick == 5, scenario: WithRaidersAtTheIsles("""{ "kind": "holdPlace", "place": "saltern-isles", "weight": 1 }"""));

        Assert.Equal([("cinder-raiders", Ashen, 300)], ArmiesAt(run, "saltern-isles"));
        Assert.Null(run.OwnerOf("saltern-isles"));
        Assert.DoesNotContain(run.Captures, c => c.Place == "saltern-isles");
    }

    [Fact]
    public void RaidersComeOverTheSeaFromTheSalternIslesAndTakeVellhavenWhileTheQueensGuardIsAway()
    {
        // Four days by sea, so the raiders land at the end of the fourth, and the Vell guard marched on Scorchgate on the
        // second. Vellhaven is an ordinary place, so they take it.
        var run = PlayUntil(r => r.Captures.Count > 0, scenario: WithRaidersAtTheIsles("""{ "kind": "capturePlace", "place": "vellhaven", "weight": 1 }"""));

        Assert.Equal([new Capture("vellhaven", Vellmark, Cinderhorde, "cinder-raiders", 3)], run.Captures);
        Assert.Equal([("cinder-raiders", Ashen, 300)], ArmiesAt(run, "vellhaven"));
    }

    /// <summary>The same war, where the Cinder Lamp can be destroyed only at the Cinderwaste.</summary>
    private static Core.Scenarios.Scenario WithALampOnlyTheCinderwasteCanDestroy() =>
        With(json => json.Replace(
            """{ "kind": "restrictedDestruction", "place": "quillmere" }""",
            """{ "kind": "restrictedDestruction", "place": "cinderwaste" }""",
            StringComparison.Ordinal));

    /// <summary>The same war, where the cinder raiders start at the Saltern Isles and strive for <paramref name="goal"/>.</summary>
    private static Core.Scenarios.Scenario WithRaidersAtTheIsles(string goal) =>
        With(json => TestScenario.Replace(
            TestScenario.Replace(json, "\"at\": \"reedmarsh\"", "\"at\": \"saltern-isles\""),
            """{ "kind": "holdPlace", "place": "reedmarsh", "weight": 1 }""",
            goal));

    /// <summary>The day the Margrave's bargain fires at the golden run's seed.</summary>
    private static int BargainTick() => Play().HostilityChanges[0].Tick;

    private static (int Crown, int Marches, int Ashen) Leaning(Run run, string faction) =>
        (run.DispositionOf(faction, Crown), run.DispositionOf(faction, Marches), run.DispositionOf(faction, Ashen));
}
