using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Reads the JSON data files (scenarios and the files they reference). Property names are camelCase,
/// unknown properties and missing required ones are errors, so a typo in the data fails loudly.
/// </summary>
/// <remarks>
/// Data is read from text, because the browser has no file system (ADR-0004), and through source-generated
/// metadata, because trimming for WebAssembly breaks reflection. Each file type has its own
/// <see cref="JsonSerializerContext"/> next to its data records, made with <see cref="NewOptions"/>, and hands
/// <see cref="Parse"/> the metadata for its top-level record.
/// </remarks>
internal static class DataFile
{
    /// <summary>
    /// The options every data file is read with. Each context needs an instance of its own, as making a context
    /// binds the options to it.
    /// </summary>
    public static JsonSerializerOptions NewOptions() => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowOutOfOrderMetadataProperties = true,
    };

    /// <summary>The text of the file at <paramref name="path"/>, or null if there is no such file.</summary>
    /// <remarks>The only file access in the core, for the <c>Load</c> methods that read data from paths.</remarks>
    /// <exception cref="ScenarioException">The path can't be read, as when it names a folder.</exception>
    public static string? ReadFile(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ScenarioException($"Could not read the file '{path}': {e.Message}", e);
        }
    }

    /// <summary>The text of the file at <paramref name="path"/>, through <paramref name="read"/>.</summary>
    /// <param name="read">Gives the text of the file at a path, or null if there is no such file.</param>
    /// <param name="what">What the file holds, for error messages, such as "scenario" or "calendar".</param>
    /// <exception cref="ScenarioException">There is no such file.</exception>
    public static string Text(Func<string, string?> read, string path, string what) =>
        read(path) ?? throw new ScenarioException($"Could not find the {what} file '{path}'.");

    /// <summary>Reads <paramref name="json"/>, the text of the file <paramref name="name"/>, as <typeparamref name="T"/>.</summary>
    /// <param name="what">What the file holds, for error messages, such as "scenario" or "calendar".</param>
    public static T Parse<T>(string name, string json, string what, JsonTypeInfo<T> type)
    {
        try
        {
            return JsonSerializer.Deserialize(json, type)
                ?? throw new ScenarioException($"The {what} file '{name}' is empty.");
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            // NotSupportedException: an object for a polymorphic type, such as an end condition, without its "kind".
            throw new ScenarioException($"The {what} file '{name}' is not valid: {e.Message}", e);
        }
    }

    /// <summary>Resolves a path written in a data file relative to the directory of that file.</summary>
    public static string Resolve(string referencingFile, string relativePath) =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(referencingFile))!, relativePath));
}
