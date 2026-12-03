using System.Text.RegularExpressions;
using LotrTactics.Core.Runs;
using static LotrTactics.Tests.Build.CompiledNames;

namespace LotrTactics.Tests.Build;

/// <summary>
/// ADR-0009: sides are scenario data, so the core names none. No string literal or identifier compiled into the core
/// says "good" or "evil", in any case or as a word inside a longer identifier ("IsGood", "evilLosses"). Comments are
/// not compiled, so they don't count.
/// </summary>
public class EngineSidesTests
{
    [Fact]
    public void TheCoreAssemblyNamesNoSide()
    {
        var side = new Regex(@"\b(good|evil)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        var named = CompiledNames.Of(typeof(Run).Assembly.Location)
            .Where(s => side.IsMatch(Words(s)))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(named.Count == 0, "The core names a side: " + string.Join(" | ", named));
    }
}
