namespace LotrTactics.Core;

/// <summary>The rule every id in the data files follows: it is present, and no other thing of its kind has it.</summary>
internal static class UniqueIds
{
    /// <summary>
    /// Checks the id of the thing at <paramref name="where"/> in a data file, and if it is present, records it with
    /// <paramref name="tryAdd"/>, which says whether it was new among the ids of its kind.
    /// </summary>
    /// <returns>Null if the id is present and new, or what is wrong with it.</returns>
    public static string? Problem(string? id, string where, Func<string, bool> tryAdd) =>
        !string.IsNullOrWhiteSpace(id) && tryAdd(id) ? null : $"{where}.id must be present and unique, but is '{id}'.";
}
