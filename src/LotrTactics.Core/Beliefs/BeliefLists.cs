namespace LotrTactics.Core.Beliefs;

/// <summary>Finds a faction's beliefs among one <see cref="FactionBeliefs"/> for each.</summary>
internal static class BeliefLists
{
    /// <summary>What <paramref name="faction"/> believes.</summary>
    /// <exception cref="KeyNotFoundException">There are no beliefs for a faction with this id.</exception>
    public static FactionBeliefs Of(this IReadOnlyList<FactionBeliefs> beliefs, string faction) => beliefs[beliefs.IndexOf(faction)];

    /// <summary>Where the beliefs of <paramref name="faction"/> are among <paramref name="beliefs"/>.</summary>
    /// <exception cref="KeyNotFoundException">There are no beliefs for a faction with this id.</exception>
    public static int IndexOf(this IReadOnlyList<FactionBeliefs> beliefs, string faction)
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
