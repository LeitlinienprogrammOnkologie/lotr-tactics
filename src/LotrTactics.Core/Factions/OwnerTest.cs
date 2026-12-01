namespace LotrTactics.Core.Factions;

/// <summary>
/// A test of who owns <paramref name="Place"/> (design §5): owned by <paramref name="Faction"/>, or by a faction on
/// <paramref name="Side"/> (its side now); exactly one of the two is given. A place no one owns passes neither. An end
/// condition and an anchor precondition on owners both make one.
/// </summary>
/// <param name="Faction">The id of the faction that must own the place, or null if <paramref name="Side"/> says instead.</param>
/// <param name="Side">The side whose factions own the place, or null if <paramref name="Faction"/> says instead.</param>
public sealed record OwnerTest(string Place, string? Faction, Side? Side)
{
    /// <summary>Whether <paramref name="owner"/>, the id of the place's owner or null, passes, with <paramref name="factions"/> giving each faction's side.</summary>
    internal bool IsMetBy(string? owner, IEnumerable<Faction> factions) =>
        owner is not null
        && (Faction is not null
            ? string.Equals(owner, Faction, StringComparison.Ordinal)
            : factions.First(f => string.Equals(f.Id, owner, StringComparison.Ordinal)).Side == Side);
}
