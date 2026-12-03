namespace LotrTactics.Core.Beliefs;

/// <summary>A run's beliefs, one <see cref="FactionBeliefs"/> for each faction, in the scenario's faction order.</summary>
internal static class BeliefLists
{
    /// <summary>What <paramref name="faction"/> believes.</summary>
    /// <exception cref="KeyNotFoundException">There are no beliefs for a faction with this id.</exception>
    public static FactionBeliefs Of(this IReadOnlyList<FactionBeliefs> beliefs, string faction) => beliefs[beliefs.IndexOf(faction)];

    /// <summary>
    /// Replaces what <paramref name="faction"/> believes with what it believes after <paramref name="learn"/>, since
    /// beliefs are immutable.
    /// </summary>
    /// <exception cref="KeyNotFoundException">There are no beliefs for a faction with this id.</exception>
    public static void Teach(this List<FactionBeliefs> beliefs, string faction, Func<FactionBeliefs, FactionBeliefs> learn)
    {
        int i = beliefs.IndexOf(faction);
        beliefs[i] = learn(beliefs[i]);
    }

    private static int IndexOf(this IReadOnlyList<FactionBeliefs> beliefs, string faction)
    {
        for (int i = 0; i < beliefs.Count; i++)
        {
            if (string.Equals(beliefs[i].Faction, faction, StringComparison.Ordinal))
            {
                return i;
            }
        }

        throw new KeyNotFoundException($"The scenario has no faction '{faction}'.");
    }
}
