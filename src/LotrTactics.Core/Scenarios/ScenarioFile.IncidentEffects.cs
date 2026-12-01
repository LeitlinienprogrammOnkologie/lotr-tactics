using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using LotrTactics.Core.Incidents;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The effects an incident can have, from the light set of design §4.1. Each acts on the subject that meets the incident
/// and names no character. Their shapes:
/// <code>
/// { "kind": "adjustPool", "pool": "will" or "hope", "by": -5, "who": "all" or "one" }   // a number other than 0
/// </code>
/// Any other kind, such as one only anchors have, is an error: an incident only nudges a run (ADR-0007).
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>The kinds of effect an incident may have: those <see cref="IncidentEffectData"/> can be read as.</summary>
    private static List<string> IncidentEffectKinds =>
        [.. IncidentsContext.IncidentEffectData.PolymorphismOptions!.DerivedTypes.Select(d => (string)d.TypeDiscriminator!)];

    /// <summary>Reads the effect <paramref name="json"/> at <paramref name="where"/>, once its kind is one an incident may have.</summary>
    private static IncidentEffect IncidentEffectOf(JsonElement json, string where)
    {
        string? kind = json.ValueKind == JsonValueKind.Object && json.TryGetProperty("kind", out var k) && k.ValueKind == JsonValueKind.String
            ? k.GetString()
            : null;
        var kinds = IncidentEffectKinds;
        if (kind is null || !kinds.Contains(kind, StringComparer.Ordinal))
        {
            throw new FormatException(
                $"{where}.kind must be one of {string.Join(", ", kinds.Select(x => $"\"{x}\""))}, but is '{kind}': an incident only nudges a run.");
        }

        IncidentEffectData data;
        try
        {
            data = json.Deserialize(IncidentsContext.IncidentEffectData)!;
        }
        catch (JsonException e)
        {
            throw new FormatException($"{where} is not valid: {e.Message}", e);
        }

        return data switch
        {
            AdjustPoolIncidentData adjust => AdjustCompanyPoolOf(adjust, where),
            DelayIncidentData delay => DelayOf(delay, where),
            GiveAwayIncidentData => new GiveAway(),
            LearnIncidentData learn => LearnOf(learn, where),
            _ => throw new FormatException($"{where} has a kind this version cannot read."),
        };
    }

    private static AdjustCompanyPool AdjustCompanyPoolOf(AdjustPoolIncidentData data, string where)
    {
        var who = data.Who switch
        {
            "all" => IncidentMembers.All,
            "one" => IncidentMembers.One,
            _ => throw new FormatException($"{where}.who must be \"all\" or \"one\", but is '{data.Who}'."),
        };

        return double.IsFinite(data.By) && data.By != 0
            ? new AdjustCompanyPool(PoolNamed(data.Pool, where), data.By, who)
            : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"{where}.by must be a number other than 0, but is {data.By}."));
    }

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(AdjustPoolIncidentData), "adjustPool")]
    [JsonDerivedType(typeof(DelayIncidentData), "delay")]
    [JsonDerivedType(typeof(GiveAwayIncidentData), "giveAway")]
    [JsonDerivedType(typeof(LearnIncidentData), "learn")]
    private abstract record IncidentEffectData;

    private sealed record AdjustPoolIncidentData(string Pool, double By, string Who) : IncidentEffectData;
}
