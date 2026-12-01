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
/// { "kind": "adjustArmy",
///   "strengthBy": -0.05,   // optional, a fraction of the army's strength from -0.1 to 0.1, other than 0
///   "moraleBy": 5 }        // optional, a number other than 0; one of the two is needed
/// </code>
/// adjustPool acts only on a company, so an incident only an army can meet cannot have it; adjustArmy acts only on an
/// army, so an incident a company could meet cannot have it.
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
            AdjustArmyIncidentData adjust => AdjustArmyByOf(adjust, where),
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

    private static AdjustArmyBy AdjustArmyByOf(AdjustArmyIncidentData data, string where)
    {
        if (data.StrengthBy is null && data.MoraleBy is null)
        {
            throw new FormatException($"{where} needs a \"strengthBy\", a \"moraleBy\" or both.");
        }

        return new AdjustArmyBy(
            data.StrengthBy is not { } strength || (strength is >= -AdjustArmyBy.MostStrengthBy and <= AdjustArmyBy.MostStrengthBy && strength != 0)
                ? data.StrengthBy ?? 0
                : throw new FormatException(string.Create(
                    CultureInfo.InvariantCulture, $"{where}.strengthBy must be a fraction from -0.1 to 0.1 other than 0, but is {data.StrengthBy}.")),
            data.MoraleBy is not { } morale || (double.IsFinite(morale) && morale != 0)
                ? data.MoraleBy ?? 0
                : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"{where}.moraleBy must be a number other than 0, but is {data.MoraleBy}.")));
    }

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(AdjustPoolIncidentData), "adjustPool")]
    [JsonDerivedType(typeof(AdjustArmyIncidentData), "adjustArmy")]
    [JsonDerivedType(typeof(DelayIncidentData), "delay")]
    [JsonDerivedType(typeof(GiveAwayIncidentData), "giveAway")]
    [JsonDerivedType(typeof(LearnIncidentData), "learn")]
    private abstract record IncidentEffectData;

    private sealed record AdjustPoolIncidentData(string Pool, double By, string Who) : IncidentEffectData;

    private sealed record AdjustArmyIncidentData(double? StrengthBy = null, double? MoraleBy = null) : IncidentEffectData;
}
