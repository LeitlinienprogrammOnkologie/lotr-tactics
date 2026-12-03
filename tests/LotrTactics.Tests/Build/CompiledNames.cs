using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

namespace LotrTactics.Tests.Build;

/// <summary>
/// The strings and names compiled into an assembly, for the build tests that check what the core names
/// (<see cref="EngineContentTests"/>, <see cref="EngineSidesTests"/>). Comments are not compiled, so they don't count.
/// </summary>
internal static class CompiledNames
{
    /// <summary>
    /// Splits identifiers into words, so that "get_ShireCalendar" reads "get Shire Calendar". The compiler also
    /// stores an identifier inside a longer one that ends with it, so "Calendar" may only appear as "get_Calendar".
    /// </summary>
    public static string Words(string text) =>
        Regex.Replace(text, "(?<=[a-z0-9])(?=[A-Z])", " ").Replace('_', ' ').Replace('-', ' ');

    /// <summary>The assembly's string literals (#US heap) and identifiers (#Strings heap).</summary>
    public static List<string> Of(string assemblyPath)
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
