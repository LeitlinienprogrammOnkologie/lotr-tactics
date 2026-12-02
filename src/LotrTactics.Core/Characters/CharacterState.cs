namespace LotrTactics.Core.Characters;

/// <summary>Where a character stands in the war (design §5).</summary>
public enum CharacterState
{
    /// <summary>In play for their side. Every character starts active.</summary>
    Active,

    /// <summary>
    /// Will broken, so the character has switched side, and is in play for the side they switched to. Reversible through specific
    /// events.
    /// </summary>
    Corrupted,

    /// <summary>
    /// Captured, imprisoned or dominated. Reversible by rescue or escape, or for the dominated, once their dominator
    /// leaves them.
    /// </summary>
    Subdued,

    /// <summary>
    /// Hope gone. In despair it is reversible, if hope is restored; given up by leaving for good (sailing West), it is not.
    /// </summary>
    GaveUp,

    /// <summary>Dead, permanently out of the war.</summary>
    Killed,
}

/// <summary>The rules of design §5's states table: who acts, and which changes of state can happen.</summary>
public static class StateRules
{
    /// <summary>
    /// Whether a character in <paramref name="state"/> acts: travels, searches, fights and pursues goals. Active
    /// characters act for the side they are on, and corrupted ones for the side they switched to (design §5), so both
    /// count for their side in the ending rule (design §10).
    /// </summary>
    public static bool Acts(CharacterState state) => state is CharacterState.Active or CharacterState.Corrupted;

    /// <summary>Whether a character can enter <paramref name="state"/> for good: giving up by leaving, and being killed.</summary>
    public static bool CanBePermanent(CharacterState state) => state is CharacterState.GaveUp or CharacterState.Killed;

    /// <summary>Whether entering <paramref name="state"/> is always for good: being killed.</summary>
    public static bool IsAlwaysPermanent(CharacterState state) => state == CharacterState.Killed;

    /// <summary>
    /// Whether a character in <paramref name="from"/>, entered for good or not, can change to <paramref name="to"/>:
    /// never to the state they are already in, and never out of a state entered for good, such as being killed.
    /// </summary>
    public static bool CanChange(CharacterState from, bool permanent, CharacterState to) =>
        from != to && !permanent && !IsAlwaysPermanent(from);
}
