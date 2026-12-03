using LotrTactics.Core.Runs;

namespace LotrTactics.Cli;

/// <summary>
/// A run's verdict (design §10): one line, after a blank line, with the side the war was decided for, by its name, the id
/// of the verdict condition or the ending that decided it, and the date, or <c>Verdict: none.</c> if nothing did. A
/// faction's view has it too, since every faction knows the verdict. A scenario without verdict conditions gets no line.
/// </summary>
internal static class VerdictReport
{
    public static void Write(Run run, TextWriter output)
    {
        if (run.Scenario.Verdicts.Count > 0)
        {
            output.Write(run.Verdict is { } verdict
                ? $"\nVerdict: {verdict.Side.Name} side, by {verdict.Id} on {RunDates.DateOf(run, verdict.Tick)}.\n"
                : "\nVerdict: none.\n");
        }
    }
}
