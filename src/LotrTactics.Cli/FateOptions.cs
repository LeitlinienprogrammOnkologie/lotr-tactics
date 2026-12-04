using System.Globalization;
using LotrTactics.Core.Placements;

namespace LotrTactics.Cli;

/// <summary>
/// Fate's options (design §3), which a command that runs a scenario can take any number of times:
/// <c>--place &lt;anchor&gt;:&lt;shift&gt;[@&lt;tick&gt;]</c>, such as <c>--place some-anchor:-30@2</c>, and
/// <c>--withdraw &lt;anchor&gt;@&lt;tick&gt;</c>. The shift has its sign, and is in percentage points or in whole fate points,
/// as the scenario's price says (<see cref="Placement"/>). The options are read before the scenario is, so here it's only a
/// number, and the core refuses what the price doesn't allow. A placement's tick defaults to 0. <see cref="Format"/> writes a
/// placement back the same way.
/// </summary>
internal static class FateOptions
{
    public const string Place = "--place";

    public const string Withdraw = "--withdraw";

    public static bool IsFateOption(string arg) => arg is Place or Withdraw;

    /// <summary>
    /// Reads the fate option at <paramref name="i"/> and its value into <paramref name="fate"/>, and moves
    /// <paramref name="i"/> on to the value.
    /// </summary>
    /// <returns>Null if it was read, or what is wrong with it.</returns>
    public static string? Read(IReadOnlyList<string> args, ref int i, List<FateInput> fate)
    {
        string option = args[i];
        if (i + 1 == args.Count)
        {
            return $"{option} needs a value: {Expected(option)}.";
        }

        string value = args[++i];
        FateInput? input = option == Place ? ParsePlacement(value) : ParseWithdrawal(value);
        if (input is null)
        {
            return $"{option} '{value}' is not {Expected(option)}.";
        }

        fate.Add(input);
        return null;
    }

    /// <summary>A placement as <c>--place</c> takes it, such as <c>some-anchor:-30@2</c>.</summary>
    public static string Format(Placement placement) =>
        $"{placement.Anchor}:{placement.Shift.ToString("+0;-0", CultureInfo.InvariantCulture)}@{placement.Tick}";

    private static string Expected(string option) =>
        option == Place
            ? "<anchor>:<shift>[@<tick>], with the shift's sign, in percentage points, such as some-anchor:-30@2, " +
                "or in fate points where the scenario prices them by the odds, such as some-hinge:+2@5"
            : "<anchor>@<tick>, such as some-anchor@3";

    private static Placement? ParsePlacement(string value)
    {
        int colon = value.LastIndexOf(':');
        if (colon < 1)
        {
            return null;
        }

        string anchor = value[..colon];
        string rest = value[(colon + 1)..];
        int at = rest.IndexOf('@', StringComparison.Ordinal);
        string shiftText = at < 0 ? rest : rest[..at];
        int tick = 0;
        if (shiftText.Length < 2 || shiftText[0] is not ('+' or '-')
            || !int.TryParse(shiftText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int shift)
            || (at >= 0 && !TryParseTick(rest[(at + 1)..], out tick)))
        {
            return null;
        }

        return new Placement(anchor, shift, tick);
    }

    private static Withdrawal? ParseWithdrawal(string value)
    {
        int at = value.LastIndexOf('@');
        return at >= 1 && TryParseTick(value[(at + 1)..], out int tick) ? new Withdrawal(value[..at], tick) : null;
    }

    private static bool TryParseTick(string text, out int tick) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out tick);
}
