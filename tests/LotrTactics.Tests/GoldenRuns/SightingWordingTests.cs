using LotrTactics.Core.Chronicles;

namespace LotrTactics.Tests.GoldenRuns;

/// <summary>
/// The milestone scenario's sighting entries read naturally whether the company that made the sighting is a company of
/// one, such as Strider keeping watch at Bree, or of many, such as the Black Riders.
/// </summary>
public class SightingWordingTests
{
    [Theory]
    [InlineData("Strider", "Strider can make out The Witch-king's riders at Bree.")]
    [InlineData("The Black Riders", "The Black Riders can make out The Witch-king's riders at Bree.")]
    public void ASightingAtAPlaceReadsNaturallyForOneSearcherOrMany(string searcher, string expected)
    {
        string text = Milestone.Scenario.Templates.SightingAtPlace!.Render(
            (ChronicleSlots.Date, "29 September 3018"),
            (ChronicleSlots.Searcher, searcher),
            (ChronicleSlots.Company, "The Witch-king's riders"),
            (ChronicleSlots.Place, "Bree"));

        Assert.Equal("29 September 3018: " + expected, text);
    }

    [Theory]
    [InlineData("Glorfindel", "Glorfindel can make out Frodo and his companions on the way from Last Bridge to Rivendell.")]
    [InlineData("The Witch-king's riders", "The Witch-king's riders can make out Frodo and his companions on the way from Last Bridge to Rivendell.")]
    public void ASightingOnARouteReadsNaturallyForOneSearcherOrMany(string searcher, string expected)
    {
        string text = Milestone.Scenario.Templates.SightingOnRoute!.Render(
            (ChronicleSlots.Date, "13 October 3018"),
            (ChronicleSlots.Searcher, searcher),
            (ChronicleSlots.Company, "Frodo and his companions"),
            (ChronicleSlots.From, "Last Bridge"),
            (ChronicleSlots.To, "Rivendell"));

        Assert.Equal("13 October 3018: " + expected, text);
    }
}
