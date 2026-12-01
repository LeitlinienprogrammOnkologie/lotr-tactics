using System.Globalization;
using LotrTactics.Core.Incidents;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The incident effects that cost a subject part of a day or bring news of where others are (design §4.1). Their shapes:
/// <code>
/// { "kind": "delay", "days": 0.5 }        // the part of the subject's next day's travel it loses, from 0 to 1
/// { "kind": "giveAway" }                   // every faction of the other side learns where the company is
/// </code>
/// </summary>
public static partial class ScenarioFile
{
    private static Delay DelayOf(DelayIncidentData data, string where) =>
        data.Days is >= 0 and <= 1
            ? new Delay(data.Days)
            : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"{where}.days must be from 0 to 1, but is {data.Days}."));

    private sealed record DelayIncidentData(decimal Days) : IncidentEffectData;

    private sealed record GiveAwayIncidentData : IncidentEffectData;
}
