namespace LotrTactics.Core.Randomness;

/// <summary>
/// Turns an id from scenario data, such as a company's or an anchor's, into a word of a <see cref="DrawKey"/>: the
/// first eight bytes (little-endian) of the SHA-256 of the UTF-8 id. Keying draws by id rather than by position in a
/// list means that adding a company to a scenario never changes the draws of the others.
/// </summary>
public static class EntityKey
{
    public static ulong Of(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return RandomStream.HashToUInt64(id);
    }
}
