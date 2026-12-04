using System.Text.RegularExpressions;
using ImportProgram = LotrTactics.MapImport.Program;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// Calibrating travel days against a journey the books date (design §5), on the invented world of
/// <see cref="ImportFixture"/>. Travellers set out at the start of the first stop's date and arrive at every later
/// dated stop by the end of its date. The days in between are split over the routes by their lengths in the layers.
/// </summary>
public class CalibrationTests
{
    /// <summary>Ashby, Brindle, and Swift Bridge 5 km along the 20 km of the Kingsway between them.</summary>
    private const string Kingsway =
        """
        { "id": "ashby", "name": "Ashby", "gis": "Ashby" },
        { "id": "swift-bridge", "name": "Swift Bridge", "crossing": { "road": ["ashby", "brindle"], "river": "Swift" } },
        { "id": "brindle", "name": "Brindle", "gis": "Brindle" }
        """;

    private const string KingswayRoutes =
        """
        { "between": ["ashby", "swift-bridge"], "way": "road", "terrain": "road", "danger": 0 },
        { "between": ["swift-bridge", "brindle"], "way": "road", "terrain": "road", "danger": 0 }
        """;

    [Fact]
    public void TheDaysBetweenTwoDatedStopsAreSplitOverTheRoutesInProportionToTheirLengths()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            Kingsway,
            KingswayRoutes,
            kmPerDay: null,
            calibration: ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")));

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        // From the start of 23 September to the end of the 26th is four days: one for 5 km, three for the other 15.
        Assert.Equal([1.0m, 3.0m], gis.LoadMap().Routes.Select(r => r.TravelDays));
    }

    [Fact]
    public void EveryOtherRouteGoesAtThePaceTheDatedJourneySetsForItsTerrainOrElseAtItsKmPerDay()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            Kingsway + """
            , { "id": "farfield", "name": "Farfield", "gis": "Farfield", "offRoad": true },
              { "id": "northcross", "name": "Northcross", "gis": "Northcross" },
              { "id": "dunholt", "name": "Dunholt", "gis": "Dunholt" }
            """,
            KingswayRoutes + """
            , { "between": ["brindle", "farfield"], "way": "crossCountry", "terrain": "moor", "danger": 0 },
              { "between": ["farfield", "northcross"], "way": "crossCountry", "terrain": "moor", "danger": 0 },
              { "between": ["brindle", "dunholt"], "way": "road", "terrain": "road", "danger": 0 },
              { "between": ["swift-bridge", "northcross"], "way": "road", "terrain": "lane", "danger": 0 }
            """,
            kmPerDay: Lane,
            calibration: ImportFixture.Journey(
                ("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018"), ("farfield", "28 September 3018"), ("northcross", null)));

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal(
            [
                1.0m, 3.0m, // the road: 20 km in four days, 5 km a day
                2.0m, // the moor: 20 km from the end of the 26th to the end of the 28th, 10 km a day
                1.4m, // on after the last date: 14.3 km of moor at 10 km a day
                3.0m, // 15 km of road off the journey at 5 km a day
                1.2m, // 12 km of lane, which the journey never takes, at the 10 km a day of kmPerDay
            ],
            gis.LoadMap().Routes.Select(r => r.TravelDays));
    }

    [Fact]
    public void ARecipeWhoseDatedJourneyCrossesEveryTerrainNeedsNoKmPerDay()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            Kingsway + """, { "id": "dunholt", "name": "Dunholt", "gis": "Dunholt" }""",
            KingswayRoutes + """, { "between": ["brindle", "dunholt"], "way": "road", "terrain": "road", "danger": 0 }""",
            kmPerDay: null,
            calibration: ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")));

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal([1.0m, 3.0m, 3.0m], gis.LoadMap().Routes.Select(r => r.TravelDays));
    }

    [Fact]
    public void ALaterJourneyKeepsTheDaysAnEarlierOneGaveARouteTheyShareAndSplitsTheRestOfItsLegOverItsOtherRoutes()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            Kingsway + """
            , { "id": "dunholt", "name": "Dunholt", "gis": "Dunholt" },
              { "id": "carrow", "name": "Carrow", "gis": "Carrow" }
            """,
            KingswayRoutes + """
            , { "between": ["brindle", "dunholt"], "way": "road", "terrain": "road", "danger": 0 },
              { "between": ["brindle", "carrow"], "way": "road", "terrain": "road", "danger": 0 }
            """,
            kmPerDay: null,
            calibration: ImportFixture.Journeys(
                [("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")],
                [("swift-bridge", "23 September 3018"), ("brindle", null), ("dunholt", "26 September 3018")]));

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal(
            [
                1.0m, 3.0m, // the first journey: 20 km in four days
                1.0m, // the second journey's four days, less the three the first gave Swift Bridge to Brindle, for 15 km
                1.7m, // 12 km off both journeys at the road's pace: 35 km in five days, 7 km a day
            ],
            gis.LoadMap().Routes.Select(r => r.TravelDays));
    }

    [Fact]
    public void AJourneyOnlyOnRoutesThatEarlierJourneysCalibratedChangesNothingIfItArrivesInTime()
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            Kingsway,
            KingswayRoutes,
            kmPerDay: null,
            calibration: ImportFixture.Journeys(
                [("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")],
                [("brindle", "1 October 3018"), ("swift-bridge", "4 October 3018")]));

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal([1.0m, 3.0m], gis.LoadMap().Routes.Select(r => r.TravelDays));
    }

    [Fact]
    public void AJourneyLeftUncalibratedWithItsReasonSetsAndChecksNothing()
    {
        using var gis = new ImportFixture();
        string calibration = ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018"));

        // Through Swift Bridge to Brindle in a day, where the calibrated journey takes four: it would fail as a check.
        var (exit, _, error) = gis.Import(
            Kingsway,
            KingswayRoutes,
            kmPerDay: null,
            calibration: calibration[..calibration.LastIndexOf('}')] + """
              , "uncalibrated": [
                {
                  "travellers": "A courier in a hurry",
                  "source": "The courier's tale",
                  "stops": [ { "place": "ashby", "date": "1 October 3018" }, { "place": "swift-bridge" }, { "place": "brindle", "date": "1 October 3018" } ],
                  "reason": "The tale says he flew, which no one else can."
                }
              ]
            }
            """);

        Assert.Equal((ImportProgram.Success, ""), (exit, error));
        Assert.Equal([1.0m, 3.0m], gis.LoadMap().Routes.Select(r => r.TravelDays));
    }

    [Fact]
    public void AJourneyLeftUncalibratedMustSayWhy()
    {
        using var gis = new ImportFixture();
        string calibration = ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018"));

        var (exit, _, error) = gis.Import(
            Kingsway,
            KingswayRoutes,
            kmPerDay: null,
            calibration: calibration[..calibration.LastIndexOf('}')] + """
              , "uncalibrated": [ { "source": "The courier's tale", "stops": [ { "place": "ashby", "date": "1 October 3018" }, { "place": "brindle", "date": "1 October 3018" } ] } ]
            }
            """);

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("'reason'", error, StringComparison.Ordinal);
    }

    /// <summary>The recipe records where each journey's dates come from (spec, "The map"; design §5).</summary>
    [Fact]
    public void ADatedJourneyMustNameItsSource()
    {
        using var gis = new ImportFixture();
        string calibration = ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018"));

        var (exit, _, error) = gis.Import(
            Kingsway,
            KingswayRoutes,
            kmPerDay: null,
            calibration: Regex.Replace(calibration, "\"source\": \"[^\"]*\", ", ""));

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("missing required properties including: 'source'", error, StringComparison.Ordinal);
    }

    [Fact]
    public void AJourneyLeftUncalibratedMustNameItsSourceToo()
    {
        using var gis = new ImportFixture();
        string calibration = ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018"));

        var (exit, _, error) = gis.Import(
            Kingsway,
            KingswayRoutes,
            kmPerDay: null,
            calibration: calibration[..calibration.LastIndexOf('}')] + """
              , "uncalibrated": [ { "stops": [ { "place": "ashby", "date": "1 October 3018" }, { "place": "brindle", "date": "1 October 3018" } ], "reason": "Too quick." } ]
            }
            """);

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains("missing required properties including: 'source'", error, StringComparison.Ordinal);
    }

    private const string Lane = """{ "lane": 10 }""";

    /// <summary>A calibration or pace the tool must refuse, the kmPerDay beside it, and what the error must say.</summary>
    public static TheoryData<string, string?, string> Refused => new()
    {
        { ImportFixture.Journey(("ashby", null), ("swift-bridge", null), ("brindle", "26 September 3018")), Lane, "a date on its first stop and on at least one more" },
        { ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", null)), Lane, "a date on its first stop and on at least one more" },
        { ImportFixture.Journey(("ashby", "23 September 3018"), ("brindle", "26 September 3018")), Lane, "from 'ashby' to 'brindle', but no route joins them" },
        { ImportFixture.Journey(("ashby", "31 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")), Lane, "September has 30 days" },
        { ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", "25 September 3018"), ("brindle", "25 September 3018")), Lane, "'brindle' on 25 September 3018" },
        { ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", "22 September 3018"), ("brindle", "26 September 3018")), Lane, "'swift-bridge' on 22 September 3018" },
        {
            ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("ashby", null), ("swift-bridge", null), ("brindle", "26 September 3018")),
            Lane,
            "takes the route 'ashby-swift-bridge' more than once"
        },
        { ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")), """{ "road": 10, "lane": 10 }""", "kmPerDay gives the terrain 'road' a pace" },
        { ImportFixture.Journey(("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")), null, "the terrain 'lane', which needs a kmPerDay" },
        { """{ "calendar": "no-such-calendar.json", "journeys": [] }""", Lane, "no-such-calendar.json" },
        { ImportFixture.Journeys(), Lane, "at least one dated journey" },
        {
            ImportFixture.Journeys(
                [("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")],
                [("swift-bridge", "23 September 3018"), ("brindle", "24 September 3018")]),
            Lane,
            "journeys[1] reaches 'brindle' on 24 September 3018, 2 days after the stop before, but routes earlier journeys calibrated already take 3.0 days of that."
        },
        {
            ImportFixture.Journeys(
                [("ashby", "23 September 3018"), ("swift-bridge", null), ("brindle", "26 September 3018")],
                [("northcross", "23 September 3018"), ("swift-bridge", null), ("brindle", "25 September 3018")]),
            Lane,
            "already take 3.0 days of that, leaving none for 'swift-bridge-northcross'"
        },
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public void ACalibrationThatCannotBeCarriedOutFailsWithTheReason(string calibration, string? kmPerDay, string reason)
    {
        using var gis = new ImportFixture();

        var (exit, _, error) = gis.Import(
            Kingsway + """, { "id": "northcross", "name": "Northcross", "gis": "Northcross" }""",
            KingswayRoutes + """, { "between": ["swift-bridge", "northcross"], "way": "road", "terrain": "lane", "danger": 0 }""",
            kmPerDay: kmPerDay,
            calibration: calibration);

        Assert.Equal(ImportProgram.ImportError, exit);
        Assert.Contains(reason, error, StringComparison.Ordinal);
    }
}
