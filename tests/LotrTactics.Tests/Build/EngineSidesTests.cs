using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using LotrTactics.Core.Runs;

namespace LotrTactics.Tests.Build;

/// <summary>
/// ADR-0009: sides are scenario data, so the core names none. No string literal or identifier compiled into the core
/// says "good" or "evil", in any case or as a word inside a longer identifier ("IsGood", "evilLosses"). Comments are
/// not compiled, so they don't count.
/// </summary>
public class EngineSidesTests
{
    /// <summary>
    /// Compiled names the batch's sides tally still carries until ticket 08 gives it one column per declared side. The
    /// merge of ticket 08 empties this list.
    /// </summary>
    private static readonly HashSet<string> UntilTicket08 = new(StringComparer.Ordinal)
    {
        "Good", "Evil", "get_Good", "get_Evil", "set_Good", "set_Evil", "<Good>k__BackingField", "<Evil>k__BackingField", ", Good = ", ", Evil = ",
    };

    [Fact]
    public void TheCoreAssemblyNamesNoSide()
    {
        var side = new Regex(@"\b(good|evil)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        var named = CompiledStrings(typeof(Run).Assembly.Location)
            .Where(s => !UntilTicket08.Contains(s))
            .Where(s => side.IsMatch(Words(s)))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(named.Count == 0, "The core names a side: " + string.Join(" | ", named));
    }

    /// <summary>Splits identifiers into words, as <see cref="EngineContentTests"/> does, so "IsGood" reads "Is Good".</summary>
    private static string Words(string text) =>
        Regex.Replace(text, "(?<=[a-z0-9])(?=[A-Z])", " ").Replace('_', ' ').Replace('-', ' ');

    /// <summary>The assembly's string literals (#US heap) and identifiers (#Strings heap).</summary>
    private static List<string> CompiledStrings(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        var strings = new List<string>();

        for (var handle = metadata.GetNextHandle(default(UserStringHandle)); !handle.IsNil; handle = metadata.GetNextHandle(handle))
        {
            strings.Add(metadata.GetUserString(handle));
        }

        for (var handle = metadata.GetNextHandle(default(StringHandle)); !handle.IsNil; handle = metadata.GetNextHandle(handle))
        {
            strings.Add(metadata.GetString(handle));
        }

        return strings;
    }
}
