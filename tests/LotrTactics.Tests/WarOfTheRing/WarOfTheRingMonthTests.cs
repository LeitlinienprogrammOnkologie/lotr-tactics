using System.Text.RegularExpressions;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Tests.Runs;
using LotrTactics.Tests.Scenarios;

namespace LotrTactics.Tests.WarOfTheRing;

/// <summary>
/// A month of the War of the Ring with its cast (ticket 25), from 23 September to 23 October 3018, played without the
/// anchors, the Ring and its verdicts (ticket 27, WarOfTheRing.CastAndArmies), with the armies holding their homes (ticket
/// 26, WarOfTheRingThreeMonthsTests), so no one is sent hunting, harmed or argued with, and what the cast does is all its
/// own: the travellers make for Rivendell by the ways their leanings choose, the Witch-king's riders go where the review
/// sends them and wait there, and everyone else holds their home.
/// </summary>
public partial class WarOfTheRingMonthTests
{
    private const int AMonth = 30;

    private static readonly Scenario Scenario = WarOfTheRing.CastAndArmies;

    public static TheoryData<ulong> Seeds { get; } = [1, 2, 3, 4, 5];

    /// <summary>
    /// The travellers come to Rivendell, each on the same day in every run: Legolas on 17 October, Boromir on the 19th, as
    /// the anchors asked of his start, the hobbits on the 20th and Gandalf on the 21st. Gimli is on his last leg from the
    /// High Pass, and Aragorn waits at Bree, where the hobbits passed him by. The Witch-king's riders wait at Andrath, and
    /// the other four Black Riders at Hobbiton. No one else stirs.
    /// </summary>
    [Theory]
    [MemberData(nameof(Seeds))]
    public void TheTravellersComeToRivendellAndEveryoneElseStaysWhereTheyStarted(ulong seed)
    {
        var month = AMonthOf(seed);

        Assert.Equal("23 October 3018", Scenario.Calendar.Format(month.Run.Date));
        Assert.Equal(
            [
                ("legolas", "17 October 3018"),
                ("boromir", "19 October 3018"),
                ("hobbits", "20 October 3018"),
                ("gandalf", "21 October 3018"),
            ],
            month.CameToRivendell);
        var gimli = Assert.IsType<OnRoute>(month.Run.Companies.Single(c => c.Id == "gimli").Position);
        Assert.Equal(("rivendell-high-pass", "rivendell"), (gimli.Route, gimli.To));

        string[] travellers = ["legolas", "boromir", "hobbits", "gandalf", "gimli", "witch-kings-riders"];
        Assert.Equal(
            Scenario.Companies.Where(c => !travellers.Contains(c.Id)).Select(c => (c.Id, c.Position)),
            month.Run.Companies.Where(c => !travellers.Contains(c.Id)).Select(c => (c.Id, c.Position)));
        Assert.Equal(new AtPlace("andrath"), month.Run.Companies.Single(c => c.Id == "witch-kings-riders").Position);
    }

    /// <summary>
    /// Their leanings keep them off the quickest ways (cast, "Companies of two or more"): Gandalf and Boromir go by Tharbad,
    /// Legolas and Gimli by Beorn's house and the High Pass, and the hobbits by Bree and Weathertop. None goes into Moria
    /// or near Dol Guldur.
    /// </summary>
    [Theory]
    [MemberData(nameof(Seeds))]
    public void TheTravellersGoByTharbadTheHighPassAndWeathertop(ulong seed)
    {
        var month = AMonthOf(seed);

        Assert.Equal(["westfold", "fords-of-isen", "gap-of-rohan", "tharbad", "the-angle", "rivendell"], month.Ways["gandalf"]);
        Assert.Equal(["gap-of-rohan", "tharbad", "the-angle", "rivendell"], month.Ways["boromir"]);
        Assert.Equal(["elvenkings-halls", "forest-gate", "beorns-house", "old-ford", "high-pass", "rivendell"], month.Ways["legolas"]);
        Assert.Equal(
            ["erebor", "dale", "esgaroth", "elvenkings-halls", "forest-gate", "beorns-house", "old-ford", "high-pass"],
            month.Ways["gimli"]);
        Assert.Equal(
            ["hobbiton", "woodhall", "bucklebury-ferry", "crickhollow", "brandywine-bridge", "bree", "weathertop", "last-bridge", "ford-of-bruinen", "rivendell"],
            month.Ways["hobbits"]);
        Assert.Equal(["sarn-ford", "andrath"], month.Ways["witch-kings-riders"]);
    }

    /// <summary>
    /// With no one hunting, no army on the march and no envoy, no one is taken, slain or in despair, and no faction changes
    /// side. Only the leaders' pull moves anyone, a point a day: Erebor and Rohan, from 80, reach 100 in twenty days, and
    /// Dale, from 65, is at 95. The rest are fixed, at 100 already, neutral, so that their leaders pull nowhere, or have no
    /// leader. No army harms a place anyone cares about, as each stands where only its own faction, or one on its side,
    /// cares.
    /// </summary>
    [Theory]
    [MemberData(nameof(Seeds))]
    public void NoOneIsTakenSlainOrTurnedAndOnlyEreborDaleAndRohanArePulledHigher(ulong seed)
    {
        var month = AMonthOf(seed);
        var pulled = new Dictionary<string, int> { ["erebor"] = 100, ["dale"] = 95, ["rohan"] = 100 };

        Assert.All(Scenario.Characters, c => Assert.Equal((c.Id, CharacterState.Active), (c.Id, month.Run.StateOf(c.Id))));
        Assert.All(Scenario.Factions, f => Assert.Equal((f.Id, Scenario.StartingSideOf(f.Id)), (f.Id, month.Run.SideOfFaction(f.Id))));
        Assert.All(Scenario.Factions, f => Assert.Equal(
            (f.Id, pulled.GetValueOrDefault(f.Id, f.Dispositions.Toward(WarOfTheRing.FreePeoples))),
            (f.Id, month.Run.DispositionOf(f.Id, WarOfTheRing.FreePeoples))));
    }

    /// <summary>
    /// The chronicle writes only sightings of a company hostile to the faction that saw it, and of one that stays where it
    /// was seen only after a week unseen (ticket 32), so friends gathering at Rivendell no longer fill it, and fewer than
    /// one line in ten is a sighting.
    /// </summary>
    [Theory]
    [MemberData(nameof(Seeds))]
    public void TheChronicleTellsOnlyOfEnemiesSeen(ulong seed)
    {
        var month = AMonthOf(seed);
        var entries = month.Run.Chronicle.Entries;
        var sightings = entries.Where(IsSighting).ToList();

        Assert.All(sightings, sighting =>
        {
            var seen = month.Run.Companies.Single(c =>
                sighting.Text.Contains($" of {c.Name} at ", StringComparison.Ordinal)
                || sighting.Text.Contains($" of {c.Name} on the way from ", StringComparison.Ordinal));
            Assert.All(sighting.KnownTo, faction => Assert.True(
                seen.Members.Any(m => Scenario.Sides.AreHostile(month.Run.SideOf(m), month.Run.SideOfFaction(faction))),
                $"\"{sighting.Text}\" is known to {faction}, who is no enemy of theirs."));
        });
        Assert.True(sightings.Count * 10 < entries.Count, $"{sightings.Count} of the month's {entries.Count} lines are sightings.");
    }

    /// <summary>
    /// Without its sighting settings, the War plays the same month: every company is where it would be, everyone is in the
    /// same state, and every faction believes the same and stands where it would, since a sighting renews beliefs whatever
    /// the chronicle writes of it. Only the chronicle differs, by the sightings the settings leave out (ticket 32).
    /// </summary>
    [Theory]
    [MemberData(nameof(Seeds))]
    public void WithoutItsSightingSettingsTheMonthPlaysTheSameAndOnlyItsChronicleTellsOfMoreSightings(ulong seed)
    {
        var settled = Run.Start(Scenario, seed);
        var unsettled = Run.Start(WithoutSightingSettings, seed);

        settled.SimulateTicks(AMonth);
        unsettled.SimulateTicks(AMonth);

        Assert.Equal(Whereabouts(unsettled), Whereabouts(settled));
        Assert.All(Scenario.Characters, c => Assert.Equal((c.Id, unsettled.StateOf(c.Id)), (c.Id, settled.StateOf(c.Id))));
        Assert.Equal(unsettled.Beliefs.Count, settled.Beliefs.Count);
        for (int i = 0; i < settled.Beliefs.Count; i++)
        {
            Assert.Equal(unsettled.Beliefs[i].Companies.ToList(), settled.Beliefs[i].Companies.ToList());
            Assert.Equal(unsettled.Beliefs[i].Characters.ToList(), settled.Beliefs[i].Characters.ToList());
        }

        Assert.All(Scenario.Factions, f => Assert.Equal(
            (f.Id, unsettled.SideOfFaction(f.Id), unsettled.DispositionOf(f.Id, WarOfTheRing.FreePeoples)),
            (f.Id, settled.SideOfFaction(f.Id), settled.DispositionOf(f.Id, WarOfTheRing.FreePeoples))));
        Assert.Equal(AllBut(IsSighting, unsettled), AllBut(IsSighting, settled));
        var fewer = settled.Chronicle.Entries.Where(IsSighting).ToList();
        var more = unsettled.Chronicle.Entries.Where(IsSighting).ToList();
        Assert.True(fewer.Count < more.Count, $"{fewer.Count} sightings were written with the settings, and {more.Count} without.");
        Assert.Equal(fewer.Select(e => (e.Tick, e.Text)), more.Select(e => (e.Tick, e.Text)).Where(s => fewer.Any(f => (f.Tick, f.Text) == s)));

        static List<(string, Position, string)> Whereabouts(Run run) =>
            [.. run.Companies.Select(c => (c.Id, c.Position, string.Join(',', c.Members)))];

        static List<ChronicleEntry> AllBut(Func<ChronicleEntry, bool> leftOut, Run run) =>
            [.. run.Chronicle.Entries.Where(e => !leftOut(e))];
    }

    /// <summary>The War's cast and armies with its "detection" as it was before ticket 32, with the reach alone.</summary>
    private static Scenario WithoutSightingSettings { get; } = WarOfTheRing.CastAndArmiesWith(text => TestScenario.Replace(
        text,
        "\"detection\": { \"reach\": 1, \"newsAgainAfterDays\": 7, \"chronicled\": \"hostile\" }",
        "\"detection\": { \"reach\": 1 }"));

    private static bool IsSighting(ChronicleEntry entry) => entry.Kind is "sightingAtPlace" or "sightingOnRoute";

    /// <summary>
    /// Plays a month at <paramref name="seed"/>, and reads from the chronicle the places each company came to, as the
    /// scenario's arrival lines tell of them, after the place it started at.
    /// </summary>
    private static Month AMonthOf(ulong seed)
    {
        var run = Run.Start(Scenario, seed);
        run.SimulateTicks(AMonth);

        var placeNamed = Scenario.Map.Places.ToDictionary(p => p.Name, p => p.Id);
        var companyNamed = Scenario.Companies.ToDictionary(c => c.Name, c => c.Id);
        var ways = Scenario.Companies.ToDictionary(c => c.Id, c => new List<string> { Assert.IsType<AtPlace>(c.Position).Place });
        var cameToRivendell = new List<(string, string)>();
        foreach (var entry in run.Chronicle.Entries)
        {
            var arrival = Arrival().Match(entry.Text);
            if (arrival.Success)
            {
                string company = companyNamed[arrival.Groups["company"].Value];
                string place = placeNamed[arrival.Groups["place"].Value];
                ways[company].Add(place);
                if (place == "rivendell")
                {
                    cameToRivendell.Add((company, entry.Date));
                }
            }
        }

        return new Month(run, ways, cameToRivendell);
    }

    /// <summary>The scenario's arrival line, "{date}: {place} is reached by {company}."</summary>
    [GeneratedRegex(@"^[^:]+: (?<place>.+) is reached by (?<company>.+)\.$")]
    private static partial Regex Arrival();

    /// <param name="Ways">The place each company started at, then each it came to, in order.</param>
    /// <param name="CameToRivendell">The companies that came to Rivendell, each with the day, in order.</param>
    private sealed record Month(Run Run, Dictionary<string, List<string>> Ways, List<(string Company, string Date)> CameToRivendell);
}
