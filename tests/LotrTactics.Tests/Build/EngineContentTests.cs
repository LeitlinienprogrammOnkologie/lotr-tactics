using System.Text.RegularExpressions;
using LotrTactics.Core.Runs;
using static LotrTactics.Tests.Build.CompiledNames;

namespace LotrTactics.Tests.Build;

/// <summary>
/// ADR-0005: the engine knows nothing about Middle-earth. Every string literal and every identifier compiled
/// into the core is checked against names from the books and from the Shire calendar, which must all come
/// from scenario data. Comments are not compiled, so examples in them don't count.
/// </summary>
public class EngineContentTests
{
    private static readonly string[] MiddleEarthNames =
    [
        "Middle-earth", "Shire", "Hobbiton", "Bag End", "Bree", "Rivendell", "Weathertop", "Bruinen", "Mordor",
        "Frogmorton", "Woodhall", "Bucklebury", "Crickhollow", "Brandywine", "Buckland", "Old Forest", "Barrow-downs",
        "Midgewater", "Last Bridge", "Trollshaws", "Baggins", "Elrond", "Witch-king",
        "Frodo", "Sam", "Merry", "Pippin", "Strider", "Aragorn", "Gandalf", "Glorfindel", "Nazgul", "Nazgûl", "Sauron", "Ring",
        "Rohan", "Isengard", "Edoras", "Westfold", "Helm", "Hornburg", "Deeping", "Isen", "Nan Curunir", "Nan Curunír", "Fangorn",
        "Huorn", "Huorns", "Uruk", "Dunland", "Dunlending", "Dunlendings", "Eored", "Éored",
        "Theoden", "Théoden", "Eomer", "Éomer", "Legolas", "Gimli", "Gamling", "Hama", "Háma", "Erkenbrand", "Saruman",
        "Treebeard", "Ent","Ents", "Entmoot", "Entwash", "Derndingle", "Wellinghall", "Grima", "Gríma", "Wormtongue",
        "Orthanc", "Meduseld",
        "Yule", "Lithe", "Overlithe", "Mid-year", "Reckoning", "Third Age",
        "January", "June", "July", "September", "October", "December",
    ];

    [Fact]
    public void TheCoreAssemblyHoldsNoMiddleEarthContent()
    {
        var pattern = new Regex(
            $@"\b({string.Join('|', MiddleEarthNames.Select(n => Regex.Escape(Words(n))))})\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        var words = CompiledNames.Of(typeof(Run).Assembly.Location).Select(Words).ToList();

        Assert.Contains(words, w => w.Contains("Calendar Date", StringComparison.Ordinal));
        Assert.DoesNotContain(words, w => pattern.IsMatch(w));
    }
}
