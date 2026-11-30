using System.Text.Json;
using System.Text.Json.Serialization;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Reads the JSON data files (scenarios and the files they reference). Property names are camelCase,
/// unknown properties and missing required ones are errors, so a typo in the data fails loudly.
/// </summary>
internal static class DataFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowOutOfOrderMetadataProperties = true,
    };

    /// <param name="what">What the file holds, for error messages, such as "scenario" or "calendar".</param>
    public static T Read<T>(string path, string what)
    {
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new ScenarioException($"Could not find the {what} file '{path}'.", e);
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json, Options)
                ?? throw new ScenarioException($"The {what} file '{path}' is empty.");
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            // NotSupportedException: an object for a polymorphic type, such as an end condition, without its "kind".
            throw new ScenarioException($"The {what} file '{path}' is not valid: {e.Message}", e);
        }
    }

    /// <summary>Resolves a path written in a data file relative to the directory of that file.</summary>
    public static string Resolve(string referencingFile, string relativePath) =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(referencingFile))!, relativePath));
}
