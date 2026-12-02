using System.Globalization;

namespace LotrTactics.Tests.Incidents;

/// <summary>The incident effects that delay a subject or tell of where companies and armies are, as JSON for an <see cref="IncidentScenario.Incident"/>.</summary>
internal static class LightEffects
{
    /// <summary>A delay of <paramref name="days"/> of the subject's next day's travel.</summary>
    public static string Delay(double days) =>
        string.Create(CultureInfo.InvariantCulture, $$"""{ "kind": "delay", "days": {{days}} }""");

    /// <summary>Gives the company away to every faction of the other side.</summary>
    public static string GiveAway => """{ "kind": "giveAway" }""";

    /// <summary>Tells the subject's factions where the nearest hostile company or army within <paramref name="reach"/> travel days is.</summary>
    public static string Learn(double reach) =>
        string.Create(CultureInfo.InvariantCulture, $$"""{ "kind": "learn", "reach": {{reach}} }""");
}
