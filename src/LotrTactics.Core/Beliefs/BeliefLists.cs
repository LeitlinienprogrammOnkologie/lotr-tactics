namespace LotrTactics.Core.Beliefs;

/// <summary>A run's beliefs, one <see cref="FactionBeliefs"/> for each faction, in the scenario's faction order.</summary>
internal static class BeliefLists
{
    /// <summary>What <paramref name="faction"/> believes.</summary>
    /// <exception cref="KeyNotFoundException">There are no beliefs for a faction with this id.</exception>
    public static FactionBeliefs Of(this IReadOnlyList<FactionBeliefs> beliefs, string faction) =>
        beliefs.FirstOrDefault(b => string.Equals(b.Faction, faction, StringComparison.Ordinal))
        ?? throw new KeyNotFoundException($"The scenario has no faction '{faction}'.");

    /// <summary>
    /// Replaces what <paramref name="faction"/> believes with what it believes after <paramref name="learn"/>, since
    /// beliefs are immutable.
    /// </summary>
    /// <exception cref="KeyNotFoundException">There are no beliefs for a faction with this id.</exception>
    public static void Teach(this List<FactionBeliefs> beliefs, string faction, Func<FactionBeliefs, FactionBeliefs> learn)
    {
        int i = beliefs.FindIndex(b => string.Equals(b.Faction, faction, StringComparison.Ordinal));
        beliefs[i >= 0 ? i : throw new KeyNotFoundException($"The scenario has no faction '{faction}'.")] = learn(beliefs[i]);
    }
}
