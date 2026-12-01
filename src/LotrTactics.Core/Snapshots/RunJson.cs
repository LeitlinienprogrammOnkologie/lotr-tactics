using System.Text.Json;
using System.Text.Json.Serialization;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Snapshots;

/// <summary>
/// Writes a run's snapshots and chronicle pages as JSON for a viewer, and reads them back (ADR-0004), with nothing lost.
/// Property names are camelCase, as in the data files, and so are states and placement states, written as strings.
/// Where a company or an army stands is an object whose <c>"kind"</c> is <c>"atPlace"</c> or <c>"onRoute"</c>.
/// </summary>
/// <remarks>
/// Through source-generated metadata, as the data files are read (<see cref="DataFile"/>), because trimming for
/// WebAssembly breaks reflection. Reading is as strict as reading a data file: an unknown or missing property is an error.
/// </remarks>
public static partial class RunJson
{
    private static readonly SnapshotJson Context = new(Options());

    /// <summary><paramref name="snapshot"/> as JSON.</summary>
    public static string Write(RunSnapshot snapshot) => JsonSerializer.Serialize(snapshot, Context.RunSnapshot);

    /// <summary><paramref name="page"/> as JSON.</summary>
    public static string Write(ChroniclePage page) => JsonSerializer.Serialize(page, Context.ChroniclePage);

    /// <summary>Reads a snapshot <see cref="Write(RunSnapshot)"/> wrote.</summary>
    /// <exception cref="JsonException"><paramref name="json"/> is not a snapshot.</exception>
    public static RunSnapshot ReadSnapshot(string json) =>
        JsonSerializer.Deserialize(json, Context.RunSnapshot) ?? throw new JsonException("The JSON is null, not a snapshot.");

    /// <summary>Reads a chronicle page <see cref="Write(ChroniclePage)"/> wrote.</summary>
    /// <exception cref="JsonException"><paramref name="json"/> is not a chronicle page.</exception>
    public static ChroniclePage ReadChroniclePage(string json) =>
        JsonSerializer.Deserialize(json, Context.ChroniclePage) ?? throw new JsonException("The JSON is null, not a chronicle page.");

    private static JsonSerializerOptions Options()
    {
        var options = DataFile.NewOptions();
        options.Converters.Add(new JsonStringEnumConverter<CharacterState>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<PlacementState>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter<Side>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        return options;
    }

    /// <summary>The source-generated metadata for snapshots and chronicle pages, used with <see cref="Options"/>.</summary>
    [JsonSerializable(typeof(RunSnapshot))]
    [JsonSerializable(typeof(ChroniclePage))]
    private sealed partial class SnapshotJson : JsonSerializerContext;
}
